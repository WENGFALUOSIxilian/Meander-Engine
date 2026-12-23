import base64,json,subprocess as s,sys,time,pathlib
serial='emulator-5554'
prefix='files/ime-qa/'
package='com.meander.me.test'
def adb(*a,timeout=60):
 return s.check_output(['adb','-s',serial,*map(str,a)],stderr=s.STDOUT,timeout=timeout)
def read(n):
 try:
  r=adb('exec-out','run-as',package,'cat',prefix+n,timeout=30).decode()
  return r if not r.startswith(('cat:','run-as:','error:')) else ''
 except Exception: return ''
def state():
 return json.loads(read('state.json'))
def wait_state(expected=None,caret=None,timeout=100):
 end=time.monotonic()+timeout; st=None
 while time.monotonic()<end:
  try:
   st=state()
   if (expected is None or st['text']==expected) and (caret is None or (st['start'],st['end'])==(caret,caret)):return st
  except Exception:pass
  time.sleep(1)
 raise RuntimeError('state mismatch '+repr(st)+' expected '+repr(expected)+' caret '+str(caret))
def command(cmd,arg=''):
 adb('shell',f"run-as {package} sh -c 'rm -f {prefix}ack.txt; printf %s \"{cmd}{arg}\" > {prefix}command.tmp; mv {prefix}command.tmp {prefix}command.txt'")
 end=time.monotonic()+75
 while time.monotonic()<end:
  if read('ack.txt')==cmd:return
  time.sleep(.7)
 raise RuntimeError('command ack timeout')
def setup(txt,caret=None,end=None):
 if caret is None:caret=len(txt)
 if end is None:end=caret
 command('setup','|'+base64.b64encode(txt.encode()).decode()+'|'+str(caret)+'|'+str(end))
 return wait_state(txt,caret if caret==end else None)
def tap(x,y):adb('shell','input','tap',x,y)
def shot(name):
 data=adb('exec-out','screencap','-p')
 assert data.startswith(b'\x89PNG\r\n\x1a\n')
 p=pathlib.Path('evidence')/(name+'.png');p.write_bytes(data);return str(p)
def paste(text):
 command('paste','|'+base64.b64encode(text.encode()).decode())
def save_log(name):
 data=adb('logcat','-d','-s','ME-IME-TRACE:I','ME-IME-QA:I','*:S')
 pathlib.Path('evidence',name+'.txt').write_bytes(data)
def main():
 arg=sys.argv[1:]
 if arg[0]=='setup':print(setup(arg[1],int(arg[2]) if len(arg)>2 else None))
 elif arg[0]=='state':print(state())
 elif arg[0]=='wait': print(wait_state(arg[1],int(arg[2]) if len(arg)>2 else None))
 elif arg[0]=='tap':
  tap(arg[1],arg[2]);time.sleep(3); print(state())
 elif arg[0]=='shot':print(shot(arg[1]))
 elif arg[0]=='paste':paste(arg[1]);print(state())
 elif arg[0]=='log':save_log(arg[1])
if __name__=='__main__': main()
