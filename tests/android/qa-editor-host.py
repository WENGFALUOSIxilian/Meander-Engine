import subprocess as S, pathlib as P, time, re, sys, os, xml.etree.ElementTree as E
from PIL import Image
serial='emulator-5554'
out=P.Path(os.environ.get('ME_QA_EVIDENCE_DIR','qa-activity-evidence'));out.mkdir(exist_ok=True)
base='files/editor-qa/'
def run(*args,timeout=45):
 return S.check_output(['adb','-s',serial,*args],timeout=timeout,stderr=S.STDOUT)
def read(name,timeout=15):
 try:
  value=run('exec-out','run-as','com.meander.me.test','cat',base+name,timeout=timeout).decode('utf-8','replace')
  if value.startswith(('cat:', 'run-as:', 'error:', '/system/bin/sh:')):return ''
  return value
 except Exception:return ''
def ack(name,fail=False):
 assert re.fullmatch(r'[a-zA-Z0-9_-]+',name)
 value=('FAIL:' if fail else '')+name
 run('shell',f"run-as com.meander.me.test sh -c 'printf %s {value} > {base}shot-ack.txt'",timeout=45)
def actual_png(name):
 b=run('exec-out','screencap','-p',timeout=60)
 if not b.startswith(b'\x89PNG\r\n\x1a\n'):raise ValueError('invalid screencap')
 (out/(name+'.png')).write_bytes(b)
def dump():
 run('shell','uiautomator','dump','/sdcard/me-qa.xml',timeout=45)
 return E.fromstring(run('shell','cat','/sdcard/me-qa.xml',timeout=20))
def dismiss_system_popup(root):
 nodes=list(root.iter('node')); texts=[n.get('text') for n in nodes]
 if any(t and ("isn't responding" in t or "is not responding" in t) for t in texts):
  for n in nodes:
   if n.get('text')=='Wait':
    print('Observed ANR overlay:',[t for t in texts if t],flush=True)
    actual_png('system-anr-before-'+str(int(time.time())))
    x1,y1,x2,y2=map(int,re.findall(r'\d+',n.get('bounds')))
    run('shell','input','tap',str((x1+x2)//2),str((y1+y2)//2),timeout=45)
    time.sleep(5);return True
 return False
def capture(name):
 for i in range(7):
  try:
   # Actual framebuffer first. A uiautomator dump of a 1000-line editor can be
   # extremely slow under TCG, so use it only to recover an obstructing dialog.
   actual_png(name)
   im=Image.open(out/(name+'.png')).convert('RGB')
   w,h=im.size
   header=im.crop((int(w*.02),int(h*.045),int(w*.98),int(h*.14)))
   bright=sum(1 for r,g,b in header.getdata() if min(r,g,b)>140)
   center=im.crop((int(w*.1),int(h*.39),int(w*.9),int(h*.65)))
   white=sum(1 for r,g,b in center.getdata() if min(r,g,b)>220)/(center.width*center.height)
   # The app's existing native surfaces are dark; fail closed on blank/loading
   # screenshots and the bright system ANR panel.
   screen_bg=im.getpixel((max(1,int(w*.008)),int(h*.08)))
   expected=((21,26,34),(28,29,32))
   bg_ok=any(sum(abs(a-b) for a,b in zip(screen_bg,e))<18 for e in expected)
   if white<.28 and bright>75 and bg_ok:
    if name=='10-completion-touch':
     point=read('completion-touch.txt').strip()
     if not re.fullmatch(r'\d+ \d+',point): raise ValueError('invalid popup touch target')
     x,y=point.split()
     run('shell','input','tap',x,y,timeout=45)
     time.sleep(1)
    ack(name); print('ACTUAL SCREENSHOT',name,flush=True);return
   print('Obstructed or loading framebuffer',name,screen_bg,bright,white,flush=True)
   root=dump()
   if dismiss_system_popup(root):continue
   time.sleep(5)
  except Exception as e: print('Screenshot retry',str(e),flush=True);time.sleep(5)
 print('Could not verify screenshot',name,flush=True);ack(name,True)

if '--resume' not in sys.argv:
 try:
  run('shell','am','force-stop','com.meander.me.test',timeout=45)
  run('shell','run-as','com.meander.me.test','rm','-f',base+'summary.txt',base+'qa.log',base+'shot-request.txt',base+'shot-ack.txt',timeout=45)
 except Exception:pass
 print(run('shell','am','start','-n','com.meander.me.test/me.editor.QaLauncherActivity',timeout=60).decode(),flush=True)
last=''; seen=set()
for i in range(400):
 log=read('qa.log')
 if log!=last:
  print(log[len(last):] if log.startswith(last) else log,end='',flush=True);last=log
  (out/'qa.log').write_text(log)
 request=read('shot-request.txt').strip()
 if re.fullmatch(r"[A-Za-z0-9_-]+",request) and request not in seen:
  capture(request);seen.add(request)
 summary=read('summary.txt').strip()
 if re.fullmatch(r"\d+ passed; \d+ failed",summary):
  print('SUMMARY FILE',summary,flush=True);(out/'summary.txt').write_text(summary);break
 if i%10==0 and not last:
  print('Waiting for test Activity startup',i,flush=True)
  try:
   root=dump();dismiss_system_popup(root);actual_png('latest-startup')
  except Exception as e:print('startup diagnostic',str(e),flush=True)
 time.sleep(3)
else: print('Test host deadline',flush=True)
try:(out/'logcat.txt').write_bytes(run('logcat','-d','-t','3000',timeout=90))
except Exception as e:print('logcat:',str(e),flush=True)
