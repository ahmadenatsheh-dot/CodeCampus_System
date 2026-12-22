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
  shot("Login4")
  login("admin@campus.edu",pw)
  click("courses");click("course:1");click("courseForm:1")
  p.locator(".photoLab input[type=file]").set_input_files("CodeCampus.API/wwwroot/study1.webp");p.wait_for_selector(".frame canvas");send();a("courseForm:1").wait_for()
  p.wait_for_selector("[data-course-picture] img");print("PASS cover")
  click("terms");a("term:new").wait_for();shot("Terms4")
  click("exams");click("subject:1");click("scope:1");click("exam:1");click("report:live:1");p.wait_for_selector("#liveData");shot("Live4");print("PASS live UI")
  click("oversight");p.wait_for_selector(".recordRow");shot('directory8');click("audit:cursor:2");a("audit:cursor:1").wait_for()
  p.locator("#adminLookup").fill("T-55");p.wait_for_selector(".recordRow:has-text('Instructor Name')");p.wait_for_timeout(350);p.locator(".recordRow").first.click();p.wait_for_selector(".auditProfile");print("PASS directory")
  uid=p.locator(".auditProfile").get_attribute("data-user")
  click(f"audit:tab:{uid}:exams:1");click("report:preview:1");click("report:exam:1");p.wait_for_selector(".reportTable");shot("stats8");print('PASS preview')
  click("results");click("subject:1");click("report:section:1");click("report:page:1:2");a("report:page:1:3").wait_for();click("report:page:1:1")
  click("report:attempt:1");p.wait_for_selector(".answerPanel");p.locator("form[data-form^=totalMark] [name=score]").fill("7");p.locator("form[data-form^=totalMark] button[type=submit]").click();p.wait_for_function("document.querySelector('.activityBody .badge, .attemptWho strong').textContent.includes('7 /')");print("PASS score")
  click("results");click("subject:1");click("report:section:1");click("report:submission:1");fill('score','8');send();p.wait_for_function("document.querySelector('.activityBody .badge, .attemptWho strong').textContent.includes('8 /')");print("PASS homework")
  adm=p.evaluate("token")
  click('profile');click('logout');login('123456@students.example.edu',pw)
  studentToken=p.evaluate("token")
  def req(url,body=None,tok=adm):
   res=p.request.fetch('http://127.0.0.1:5277/api/'+url,headers={'Authorization':'Bearer '+tok},method='POST' if body is not None else 'GET',data=body)
   if not res.ok: print('HTTP',res.status);return res.status
   return res.json() if res.text() else 200
  def second(path,tok=adm):
   return p.request.get('http://127.0.0.1:5278/api/'+path,headers={'Authorization':'Bearer '+tok})
  assert second("images/courses/1").status==200
  assert len(req("terms"))==1
  print("PASS second process sees shared cover")
  p.context.grant_permissions(['clipboard-read','clipboard-write'])
  click('exams');click('exam:1');click('start:1')
  if p.locator('#answer').count()==0 and p.locator('[name=answer]').count():click('goto:1')
  from datetime import datetime,timedelta,timezone
  def future(n):return (datetime.now(timezone.utc)+timedelta(seconds=n)).isoformat()
  def newTerm(n):return dict(name='New semester',academicYear='2027',type=2,start=future(n),end=future(n+500))
  p.wait_for_selector(".test")
  last=req('oversight/users?q=admin@')['items'][0]
  assert req("oversight/users/"+str(last["id"])+"/access",dict(action="permanent",reason="guard"))==409
  print("PASS last admin protection")
  assert req('review/live/1')['stats']['active']==1
  h=req('review/attempt/1/history')['items'][0]
  assert req('review/attempt/1/restore/'+str(h["id"]),dict(reason="Correction"))==200
  assert req('reports/attempts/1/detail')['item']['totalScore']==1
  assert req('review/exam/1/hide',dict())==200
  assert req('review/exam/1/release',dict())==200
  print('PASS live monitoring, restoration and release')
  sec=req('Section',dict(courseId=1,sectionNumber=2,instructorKey='T-55'))
  assert sec.get('joinCode') is None
  ex=req('Exam',dict(title="Multi test",sectionId=1,additionalSections=[sec['id']],durationInMinutes=10,startTime=future(400),maxAttempts=1))
  form=p.request.post('http://127.0.0.1:5277/api/coursework',headers={'Authorization':'Bearer '+adm},multipart={'sectionId':'1','additionalSections':str(sec['id']),'title':'Shared activity','instructions':'Implementation','dueAt':future(3600),'points':'10','holdGrades':'false'})
  assert form.ok,form.status
  assert len(next(x for x in req('coursework') if x['title']=='Shared activity')['sectionIds'])==2
  print("PASS multi-assignment")
  assert len(next(x for x in req('Exam') if x['id']==ex['id'])['sectionIds'])==2
  assert all(x['title']!='Multi test' for x in req('Exam',None,studentToken))
  print('PASS multi section exam and draft')
  assert req('terms',newTerm(2000))==200
  old=req('Semester/active')['id'];scheduled=req('terms')[0]['id']
  assert req(f'terms/{scheduled}/activate',{})==200
  assert req('Semester/active')['id']==scheduled
  assert req('workspace/sections')==[] and req('Exam')==[] and req('coursework')==[]
  assert req(f'terms/{old}/archive')['items'][0]['courseCode']=='5050'
  assert len(req('Question/exam/1/student',None,studentToken))==2
  print('PASS manual transition and archive')
  p.context.set_offline(True)
  p.locator("#answer").fill("draft")
  p.wait_for_timeout(600)
  assert p.evaluate('examSession.failed.size')==1
  p.context.set_offline(False)
  p.wait_for_function("examSession.failed.size===0 && examSession.pending.size===0")
  assert req('StudentAnswer/attempt/25',None,studentToken)[0]['selectedAnswer']=='draft'
  print("PASS offline recovery")
  editor=p.locator("#answer");editor.fill('print(42)');editor.press('Control+a');editor.press('Control+c');editor.press('Control+v');p.wait_for_timeout(400);assert editor.input_value()=='print(42)';print('PASS clipboard')
  p.evaluate("navigator.clipboard.writeText('external')");editor.press('Control+v');p.wait_for_selector('.endNotice');assert p.locator('body').inner_text().strip()=='راجع مدرس المساق';print("PASS closed")
  result=req('ExamAttempt/25',None,studentToken)
  assert result['totalScore']==5 and not any('violation' in k.lower() for k in result)
  assert req('review/exam/1/hide',{})==200
  assert req('ExamAttempt/25',None,studentToken).get('totalScore') is None
  assert req(f'terms/{old}/archive',None,studentToken)['items'][0]['exams'][0].get('score') is None
  assert req('review/exam/1/release',{})==200
  assert req(f'terms/{old}/archive',None,studentToken)['items'][0]['exams'][0]['score']==5
  print("PASS archived student grade visibility and event privacy")
  studentId=req('oversight/users?q=123456')['items'][0]['id']
  url='oversight/users/'+str(studentId)
  event=req(url+'/events')['items'][0];assert event['totalScore']==5 and event['violationCount']==1
  assert req(url,None,studentToken)==403
  assert req(url+'/access',dict(action='permanent',reason='test'))['self']==False
  assert req('Auth/session',None,studentToken)==401 and second('Auth/session',studentToken).status==401
  req(url+'/access',dict(action='restore',reason='restore'))
  assert req('Auth/session',None,studentToken)==401 and second('Auth/session',studentToken).status==401
  assert len(req(url+'/history')['items'])==2
  print('PASS ban, revoke, audit')
  req(url+'/access',dict(action='temporary',reason='temporary',until=future(2)))
  assert req(url)['person']['blocked']
  assert req('terms',newTerm(2))==200
  import time
  time.sleep(13)
  assert req('Semester/active')['id']!=scheduled
  assert len([x for x in second("terms").json() if x['state']=='active'])==1
  assert not req(url)['person']['blocked'];print('PASS scheduled activation + automatic ban expiry')
 except:
  print(p.locator('body').inner_text()[-400:]);shot("err8");raise
