from playwright.sync_api import sync_playwright
from pathlib import Path
import socketserver,threading,queue,email,re,os
codes=queue.Queue()
class Handler(socketserver.StreamRequestHandler):
 def handle(self):
  def send(s):self.wfile.write((s+'\r\n').encode())
  send('220 localhost')
  while line:=self.rfile.readline():
   cmd=line.split()[0].lower()
   if cmd==b'quit':send('221 bye');return
   if cmd==b'data':
    send('354 go');msg=b''
    while (part:=self.rfile.readline())!=b'.\r\n':msg+=part
    body=email.message_from_bytes(msg).get_payload(decode=True).decode()
    m=re.search(r"\b\d{6}\b",body)
    if m:codes.put(m[0])
   send('250 OK')
socketserver.ThreadingTCPServer.allow_reuse_address=True
server=socketserver.ThreadingTCPServer(('127.0.0.1',25544),Handler)
threading.Thread(target=server.serve_forever,daemon=True).start()
with sync_playwright() as w:
 b=w.chromium.launch(executable_path=os.environ.get('CHROMIUM'),args=['--no-sandbox','--disable-gpu','--no-zygote'])
 p=b.new_page(viewport={"width":1366,"height":830},timezone_id='Asia/Hebron')
 p.set_default_timeout(15000)
 p.on("pageerror",lambda e: print("JS",e.stack[:350]))
 p.on("response",lambda r: print(r.status,r.url) if r.status>=400 else None)
 p.goto("http://127.0.0.1:5277/")
 pw=os.environ["TEMP_PASSWORD"]+'aA8!'
 def a(key):return p.locator(f'[data-a="{key}"]').first
 def click(key):a(key).click()
 def fill(n,v):p.locator('[name='+n+']').fill(v)
 def send():p.locator('button[type=submit]').click()
 def step(name):p.wait_for_function('v=>authStep===v && !document.querySelector("[aria-busy=true]")',arg=name)
 def pin(ty=False):
  p.wait_for_selector('.otpInput');c=codes.get(timeout=4);assert not p.locator('button[type=submit]').count()
  if ty:p.keyboard.type(c)
  else:p.locator('.otpInput').first.fill(c)
 def shot(n):
  p.evaluate("document.fonts.ready");p.wait_for_timeout(270);p.screenshot(path="test-output/"+n+".png",full_page=True)
 def login(mail,password):
  fill('email',mail);fill('password',password);send();step('verify-2fa');shot("OTP-Phase1");pin(True);p.wait_for_function("!!token && !!me");p.wait_for_selector("main")
 try:
  pw=os.environ["TEMP_PASSWORD"]
  import time,concurrent.futures,urllib.request,collections
  rejected=[];p.on("response",lambda r:rejected.append(r.status) if r.status>=400 else None)
  sessions=[]
  for index in range(1,6):
   login(f'9{index:06d}@students.example.edu',pw)
   sessions.append(p.evaluate('token'))
   if index<5:
    click('profile');click('logout')
  click('results')
  p.wait_for_selector('[data-a^="result:"] .ccBadge')
  assert '/ 10' in p.locator('[data-a^="result:"] .ccBadge').first.inner_text()
  assert '/ 10' in p.locator('.workRow .ccBadge').first.inner_text()
  print('PASS both score denominators')
  shot('scores')
  def read(i):
   url='http://127.0.0.1:5277/api/'+['Exam','workspace/sections','coursework','ExamAttempt/my'][i%4]
   t=time.monotonic()
   with urllib.request.urlopen(urllib.request.Request(url,headers={'Authorization':'Bearer '+sessions[i%5]}),timeout=12) as response:
    response.read();return response.status,round(1000*(time.monotonic()-t))
  with concurrent.futures.ThreadPoolExecutor(max_workers=5) as pool:
   rs=list(pool.map(read,range(200)))
  print('reads',collections.Counter(r[0] for r in rs),'p95',sorted(r[1] for r in rs)[189])
  for lang in ('ar','en'):
   for mode in ('dark','light'):
    p.evaluate('async ([l,m])=>{ar=l==="ar";document.documentElement.dataset.mode=m;language();await load()}',[lang,mode])
    for width in (320,360,390,768,1024,1440):
     p.set_viewport_size({'width':width,'height':840})
     for key in ('home','courses','exams','homework','results','calendar','profile'):
      size=p.evaluate('async k=>{await action(k);await new Promise(r=>requestAnimationFrame(r));return document.body.scrollWidth}',key)
      assert size<=width,(key,width,lang,mode,size)
  assert not rejected,rejected
  print('done')
 except:
  print(p.locator('body').inner_text()[-220:]);raise
