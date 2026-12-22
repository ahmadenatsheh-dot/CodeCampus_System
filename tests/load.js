import http from "k6/http";
import { check, sleep } from "k6";
import exec from "k6/execution";
import { SharedArray } from "k6/data";
// Use dedicated, synthetic staging sessions only. One token per VU.
const sessions = new SharedArray("sessions",()=>JSON.parse(open(__ENV.SESSIONS)));
const host=__ENV.STAGING_URL;
if(!/^https:\/\//.test(host)&&!/^http:\/\/127\.0\.0\.1:/.test(host))throw Error("HTTPS staging URL required");
const vus=Number(__ENV.VUS||5);
if(vus>sessions.length)throw Error("Provide distinct test sessions");
export const options={stages:[{duration:"30s",target:vus},{duration:__ENV.DURATION||"2m",target:vus},{duration:"30s",target:0}],
 thresholds:{http_req_failed:["rate<0.001"],"http_req_duration{kind:read}":["p(95)<300"]},
 summaryTrendStats:["count","avg","p(95)","p(99)","max"]};
export default function(){
 const s=sessions[exec.vu.idInTest-1];
 const routes=s.admin?["oversight/users?q=Demo","oversight/users?role=2&state=active","reports/section/"+s.section]:["Exam","workspace/sections","coursework","ExamAttempt/my"];
 const route=routes[exec.vu.iterationInScenario%routes.length];
 const res=http.get(host+"/api/"+route,{headers:{Authorization:"Bearer "+s.token},tags:{kind:"read",name:route.split("/")[0]},redirects:0});
 check(res,{"authorized result":r=>r.status===200});sleep(1);
}
