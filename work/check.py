# 사용: python -X utf8 check.py 00 01 ...   번역 누락과 서식 기호를 검사한다
import sys,re,os,collections
D=os.path.dirname(os.path.abspath(__file__)); P=re.compile(r'%%|%[\d.]*[sdfi]|\{#[^}]*\}|\$[^;\s]*;|\\n')
def rd(p): return dict(l.rstrip('\n').split('\t',1) for l in open(p,encoding='utf-8') if '\t' in l)
bad=0
for n in sys.argv[1:]:
    a=rd(f'{D}/in/{n}.tsv'); o=f'{D}/out/{n}.tsv'
    if not os.path.exists(o): print(n,'파일 없음'); bad+=1; continue
    b=rd(o); m=[k for k in a if not b.get(k,'').strip()]; x=[k for k in b if k not in a]
    f=[k for k in a if k in b and collections.Counter(P.findall(a[k]))!=collections.Counter(P.findall(b[k]))]
    e=[k for k in a if k in b and not re.search('[가-힣]',b[k])]
    print(f'{n}: 원문 {len(a)} 번역 {len(b)} 누락 {len(m)} 모르는번호 {len(x)} 서식불일치 {len(f)} 한글없음 {len(e)}'); bad+=len(m)+len(x)+len(f)
    for k in (m+x+f)[:12]: print('   ',k,a.get(k,'')[:90],'=>',b.get(k,'')[:90])
print('통과' if not bad else f'고칠 것 {bad}')
