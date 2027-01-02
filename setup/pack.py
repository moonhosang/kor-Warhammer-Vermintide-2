# 올릴 것 둘을 만든다: 저장소 맨 위의 zip과 한 줄 설치가 부르는 install.ps1. 쓰는 법: python setup/pack.py 1.2.12
# 시각을 고정하므로 언제 만들어도 같은 zip이 나온다. exe는 넣지 않는다(설치할 때 소스로 만든다)
import sys,os,hashlib,zipfile
ver=sys.argv[1]; R=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); rd=lambda p:open(os.path.join(R,p),'rb').read()
assert f'[{ver}, '.encode() in rd('src/App.cs') and f'v{ver}'.encode() in rd('README.txt'),'버전 표기가 다릅니다'
F={f:rd('src/'+f) for f in('App.cs','Reader.cs','Capture.cs','Scene.cs','Matcher.cs','GameText.cs','Zstd.cs')}
F.update({os.path.basename(p):rd(p) for p in('setup/setup.cs','fonts/SongMyung-Regular.ttf','fonts/OFL-SongMyung.txt','korean_base.tsv','korean_extra.tsv','korean_fix.tsv','korean_terms.tsv','README.txt')})
ps=rd('setup/install.ps1').decode('ascii').replace('\r\n','\n').replace('@VER@',ver).replace('@HASH@','\n'.join(f"    '{n}' = '{hashlib.sha256(d).hexdigest().upper()}'" for n,d in F.items())).replace('\n','\r\n').encode('ascii')
F['install.ps1']=ps; F['설치.cmd']=rd('setup/install.cmd').replace(b'\r\n',b'\n').replace(b'\n',b'\r\n')
with zipfile.ZipFile(os.path.join(R,'VT2_Korean_Overlay.zip'),'w') as Z:
    for n,d in F.items(): i=zipfile.ZipInfo('VT2_Korean_Overlay_Setup/'+n,(2027,1,2,0,0,0)); i.compress_type=zipfile.ZIP_DEFLATED; Z.writestr(i,d)
open(os.path.join(R,'install.ps1'),'wb').write(ps)
for n in('VT2_Korean_Overlay.zip','install.ps1'): print(n,len(rd(n)),hashlib.sha256(rd(n)).hexdigest())
