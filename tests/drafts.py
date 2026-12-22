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
  from datetime import datetime,timedelta,timezone
  def future(n):return (datetime.now(timezone.utc)+timedelta(seconds=n)).isoformat()
  def api(path,form=None):
   r=p.request.fetch('http://127.0.0.1:5277/api/'+path,headers={'Authorization':'Bearer '+token},method='GET' if form is None else 'POST',multipart=form)
   if r.status!=200:return r.status
   return r.json()
  def views(name):
   for width in [320,360,390,768,1366]:
    p.set_viewport_size(dict(width=width,height=810));p.wait_for_timeout(200)
    if p.evaluate('document.body.scrollWidth')>width:print('overflow',name,width)
    if width in (360,1366):shot(name+str(width))
   print('checked',name)
  views('login')
  login('teacher@campus.edu',pw);token=p.evaluate('token');views('teacher')
  click('homework');click('subject:1');click('scope:1');click('createTask:1')
  p.locator('[name=publishMode]').select_option('scheduled')
  assert p.locator('[name=publishAt]').is_enabled()
  views('create')
  p.locator('[name=publishMode]').select_option('manual')
  fill('title','Manual');fill('instructions','Test QA');fill('dueAt',(datetime.now()+timedelta(days=5)).strftime('%Y-%m-%dT10:00'));send()
  p.wait_for_timeout(1100)
  items=api('coursework')
  print('items',[(x['title'],x['status']) for x in items])
  key=next(x['id'] for x in items if x['title']=='Manual')
  click('task:'+str(key));p.wait_for_timeout(700);views('draft')
  click('editDraft:'+str(key))
  assert p.locator('[name=publishMode]').input_value()=='manual'
  fill('title','Edited')
  send();p.wait_for_timeout(700)
  assert any(x['id']==key and x['title']=='Edited' and x['status']==1 for x in api('coursework'))
  click('task:'+str(key));click('editDraft:'+str(key))
  p.locator('[name=publishMode]').select_option('immediate')
  send();p.wait_for_timeout(800)
  assert any(x['id']==key and x['status']==2 for x in api('coursework'))
  print('PASS draft edit and publish')
  stale=p.request.put('http://127.0.0.1:5277/api/coursework/'+str(key)+'/draft',headers={'Authorization':'Bearer '+token},multipart=dict(sectionId='1',title='Stale',instructions='QA',dueAt=future(3600),points='10',holdGrades='false',publishMode='manual'))
  assert stale.status==409,stale.status
  print('PASS published assignment protected')
  def post(mode,delay=0):
   f=dict(sectionId='1',title=mode,instructions='QA',dueAt=future(3600),points='10',expected='Stack',holdGrades='false',publishMode=mode)
   if delay:f['publishAt']=future(delay)
   return api('coursework',f)
  assert (post('immediate'),post('scheduled',4000),post('scheduled',14))==(204,400,204)
  assert post('manual')==204
  print('PASS publish modes and invalid deadline')
  click('profile');click('logout');login('123456@students.example.edu',pw);token=p.evaluate('token')
  assert any(x['id']==key for x in api('coursework'))
  print('before', [x['title'] for x in api('coursework')])
  views('student')
  item=next(x for x in api('coursework') if x['title']=='immediate')
  assert item.get('expected') is None
  assert all(x['title']!='manual' for x in api('coursework'))
  url='coursework/'+str(item['id'])+'/submit'
  assert api(url,{'answer':'  sTaCk  '})==204
  assert api(url,{'answer':'Stack'})==409
  assert next(x['score'] for x in api('coursework') if x['title']=='immediate')==10
  print('score',next(x['score'] for x in api('coursework') if x['title']=='immediate'))
  click('homework');p.wait_for_timeout(700);views('work')
  for _ in range(24):
   if any(x['title']=='scheduled' for x in api('coursework')):break
   p.wait_for_timeout(1000)
  assert any(x['title']=='scheduled' for x in api('coursework'))
  print('after',[x['title'] for x in api('coursework')])
 except:
  print(p.locator('body').inner_text()[-450:]);shot('extraerror');raise
