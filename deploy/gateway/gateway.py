"""Private sidecar. Bind to loopback in the API pod. Never expose through Ingress."""
import os, re, secrets, time
import boto3
from botocore.config import Config
from botocore.exceptions import ClientError
import redis
from flask import Flask, Response, abort, request

app = Flask(__name__)
app.config["MAX_CONTENT_LENGTH"] = 6 * 1024 * 1024
secret = os.environ["BRIDGE_TOKEN"]
namespace = os.environ["CAMPUS_NAMESPACE"]
if len(secret) < 32 or not re.fullmatch("[a-zA-Z0-9_-]{1,64}", namespace):
    raise RuntimeError("Check namespace and bridge token")
bucket = os.environ["S3_BUCKET"]
s3 = boto3.client("s3", endpoint_url=os.getenv("S3_ENDPOINT") or None,
                  config=Config(signature_version="s3v4", retries={"max_attempts": 2}))
cache = redis.Redis.from_url(os.environ["REDIS_URL"],socket_timeout=1,socket_connect_timeout=1)
increment = cache.register_script("""
local n=redis.call('INCR',KEYS[1])
if n==1 then redis.call('EXPIRE',KEYS[1],ARGV[1]) end
return n
""")

@app.before_request
def authenticate():
    if not secrets.compare_digest(request.headers.get("X-Bridge","").encode(),secret.encode()):
        abort(403)

@app.post("/rate/<key>")
def throttle(key):
    if not re.fullmatch("[A-F0-9]{64}",key):
        abort(400)
    return str(increment(keys=[namespace+":rate:"+key],args=[60]))

@app.route("/cache/<key>",methods=["GET","PUT"])
def immutable(key):
    if not re.fullmatch("snapshot-[0-9]+",key):
        abort(400)
    name=namespace+":"+key
    if request.method=="PUT":
        cache.set(name,request.get_data(),ex=900,nx=True)
        return "",204
    value=cache.get(name)
    return Response(value,mimetype="application/json") if value else ("",404)

@app.route("/objects/<filename>",methods=["GET","PUT","DELETE"])
def objects(filename):
    if not re.fullmatch(r"(?:(?:section|avatar|course)-[0-9]+-[0-9]+\.jpg|[0-9a-f]{32}\.pdf)",filename):
        abort(400)
    args={"Bucket":bucket,"Key":namespace+"/"+filename}
    try:
        if request.method=="PUT":
            s3.put_object(**args,Body=request.get_data(),ContentType="application/octet-stream",CacheControl="private,no-store")
        elif request.method=="DELETE":
            s3.delete_object(**args)
        else:
            s3.head_object(**args)
            # Only the authorized API receives the URL. Keep signed query strings out of logs.
            return Response(s3.generate_presigned_url("get_object",Params=args,ExpiresIn=45),mimetype="text/plain")
    except ClientError as exc:
        if exc.response["ResponseMetadata"]["HTTPStatusCode"]==404:
            abort(404)
        abort(503)
    return "",204
