"""实际模拟器触摸回归；先安装仅测试 APK、启动 ImeQaActivity 和 LatinIME。
默认针对验收用 600x1020 / 240dpi AVD。坐标须与实际键盘截图核对。
"""
import importlib.util, pathlib, time, json, os, sys
from PIL import Image, ImageChops

spec = importlib.util.spec_from_file_location("ime", pathlib.Path(__file__).with_name("qa-ime-host.py"))
ime = importlib.util.module_from_spec(spec)
spec.loader.exec_module(ime)
out = pathlib.Path(os.getenv("ME_HORIZONTAL_EVIDENCE_DIR", "horizontal-evidence"))
out.mkdir(exist_ok=True)

def report(name, st):
    clean = {k:v for k,v in st.items() if k != 'text'}
    print(name, json.dumps(clean, ensure_ascii=False), flush=True)

def wait(expected, test, timeout=50):
    end=time.monotonic()+timeout
    st=None
    while time.monotonic()<end:
        try:
            st=ime.state()
            if st['text']==expected and test(st): return st
        except Exception: pass
        time.sleep(.7)
    raise AssertionError(f"state not reached: { {k:v for k,v in (st or {}).items() if k!='text'} }")

def capture(name):
    p=out/(name+'.png')
    p.write_bytes(ime.adb('exec-out','screencap','-p'))
    return p

def swipe(x1,y1,x2,y2):
    ime.adb('shell','input','swipe',x1,y1,x2,y2,2500)
    time.sleep(2)

def main():
    # All lines contain visually distinct segments; actual long and short rows.
    line="txt "+("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789"*28)[:996]
    text=line+"\n短行\n"+line.lower()+"\n"+line
    if "--resume-pan" in sys.argv:
        a=out/'01-before-horizontal.png'
        assert a.exists(), "resume requires actual pre-pan screenshot"
    else:
        ime.setup(text,0)
        st=wait(text,lambda s:s['layoutLines']==4 and s['scrollX']==0)
        # Real screen before/after native finger drag.
        report('START',st); a=capture('01-before-horizontal')
        swipe(510,180,155,180)
    st=wait(text,lambda s:s['scrollX']>50 and s['scrollY']==0)
    report('SWIPE LEFT',st); b=capture('02-after-horizontal')
    # Compare only pixels of the fixed gutter on actual screenshots (excluding
    # keyboard, cursor and transient platform scroll indicator).
    ia,ib=Image.open(a).convert('RGB'),Image.open(b).convert('RGB')
    box=(20,155,80,270)
    assert ImageChops.difference(ia.crop(box),ib.crop(box)).getbbox() is None, "gutter pixels moved"
    assert ImageChops.difference(ia.crop((100,145,550,270)),ib.crop((100,145,550,270))).getbbox() is not None
    print("PASS fixed gutter pixels identical and text pixels changed",flush=True)
    swipe(155,180,510,180)
    st=wait(text,lambda s:s['scrollX']<50 and s['scrollY']==0)
    report('SWIPE RIGHT',st); capture('03-return-horizontal')
    # Touch visible text after horizontal panning; use actual keyboard Return
    # via screenshot-confirmed coordinates, not a hardware key event.
    swipe(510,180,155,180)
    st=wait(text,lambda s:s['scrollX']>50); report('PAN AGAIN',st)
    ime.tap(340,182); time.sleep(2)
    st=ime.state(); report('TAP SCROLLED TEXT',st)
    assert 0 < st['start'] < len(line) and st['start']==st['end']
    offset=st['start']
    # Native keyboard is LatinIME, Return confirmed by screen capture.
    capture('04-caret-after-pan')
    ime.tap(555,966)
    changed=text[:offset]+"\n"+text[offset:]
    st=wait(changed,lambda s:s['start']==offset+1 and s['layoutLines']==5)
    report('LATINIME TOUCH RETURN',st);capture('05-native-return')
    # Native text injection through ADB for typing (not proof of soft-key touch).
    ime.adb('shell','input','text','Z')
    st=wait(changed[:offset+1]+"Z"+changed[offset+1:],lambda s:s['start']==offset+2)
    assert st['scrollX']-2 <= st['caretX'] <= st['scrollX']+st['viewportWidth']+2
    report('TYPE AFTER PAN',st);capture('06-after-input')
    ime.adb('shell','input','keyevent',67)
    st=wait(changed,lambda s:s['start']==offset+1);report('DELETE',st)
    # Actual native clipboard paste, including newlines and a long line.
    paste="txt "+("LONG"*250)+"\n短行"
    ime.setup("",0); ime.paste(paste)
    st=wait(paste,lambda s:s['layoutLines']==2 and s['start']==len(paste))
    report('LONG CLIPBOARD PASTE',st);capture('08-long-paste')
    # A 1000-row native document: touch vertical and diagonal scroll with
    # actual content still intact and native row counts unchanged.
    many="\n".join(f"txt {i:04d} "+(line[:100] if i%20==0 else "短行") for i in range(1,1001))
    ime.setup(many,0)
    st=wait(many,lambda s:s['layoutLines']==1000 and s['scrollY']==0)
    report('1000 ROWS',st)
    swipe(400,500,400,245)
    st=wait(many,lambda s:s['scrollY']>50)
    report('VERTICAL TOUCH',st);capture('07-vertical-touch')
    print('PASS native touch horizontal, fixed gutter pixel comparison, caret tap, soft Return, typing/delete, vertical touch',flush=True)

if __name__=='__main__': main()
