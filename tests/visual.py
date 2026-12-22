import os
from pathlib import Path
from playwright.sync_api import sync_playwright
# Exercise the deployed frontend using the bundled read-only fixture.
root=Path('CodeCampus.API/wwwroot')
example=Path('CodeCampus_Phase4_Preview.html').read_text().split('<script>window.previewData=')[1].split(';window.previewPhotos')[0]
html=(root/'index.html').read_text().replace('<head>',f'<head><base href="{root.resolve().as_uri()}/">').replace('<script src="icons', '<script>window.previewData='+example+'</script><script src="reports.js"></script><script src="oversight.js"></script><script src="icons').replace('</body>','<script>api=async path=>demoRead(path)</script></body>')
out=Path("test-output")
out.mkdir(exist_ok=True)
(out/"fixture.html").write_text(html)
errors=[]
with sync_playwright() as w:
 b=w.chromium.launch(executable_path=os.environ.get('CHROMIUM'),args=['--no-sandbox','--disable-gpu','--no-zygote'])
 p=b.new_page(viewport={'width':1366,'height':830})
 p.set_default_timeout(3500)
 p.on("pageerror",lambda e:errors.append(str(e)))
 p.goto((out/'fixture.html').resolve().as_uri())
 p.wait_for_selector('main');p.evaluate('document.fonts.ready')
 p.on("requestfailed",lambda r: print('network',r.url[:65]))
 for width in [1440,360,768,1024,1920,320,390]:
  p.set_viewport_size({'width':width,'height':850})
  for lang in ['ar','en']:
   for mode in ['dark','light']:
    p.evaluate('async ([lang,mode])=>{ar=lang==="ar";document.documentElement.dataset.mode=mode;page="home";detail=null;await load()}',[lang,mode])
    for key,path in [('Home','home'),('Courses','courses'),('Sections','sections'),('Subjects','exams'),('Scopes','exams subject:1'),('Exams','exams subject:1 scope:1'),('NewExam','exams scope:1 newExam:1'),('Exam','exams scope:1 exam:1'),('Builder','exams scope:1 exam:1 newQ:1 generate'),('Assignment','homework scope:1 task:1'),('NewTask','homework scope:1 createTask:1'),('Directory','oversight'),('Person','oversight audit:user:1'),('History','oversight audit:user:1 audit:tab:1:events:1'),('Stats','results report:section:1'),('Attempt','results report:attempt:1'),('Live','exams report:live:1'),('Calendar','terms'),('Archive','archive term:archive:2'),('Login','login'),('Signup','signup')]:
     size=p.evaluate('''async k=>{for(const x of k.split(" "))if(x==="generate")makeTemplates(1,{kind1:1,kind2:1,kind3:1});else if(x==="login"||x==="signup")auth(x);else await action(x);await new Promise(r=>requestAnimationFrame(r));return document.body.scrollWidth}''',path)
     if size>width:errors.append((key,width,lang,mode,size))
     if (width,lang,mode) in [(1440,'ar','dark'),(360,'ar','light'),(768,'en','dark')] and key in ['Directory','Person','Stats','Attempt','Live','Subjects','Login','Signup','Archive','NewExam','Scopes']:
      p.wait_for_timeout(170);p.screenshot(path='test-output/V4'+key+str(width)+'.png')
 assert not errors,errors
 print('PASS 588 layout checks')
