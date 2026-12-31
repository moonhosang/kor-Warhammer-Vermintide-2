# 영어에 그 낱말이 있을 때만 한글 표기를 하나로 맞추고 조사를 고친다. 결과는 korean_extra.tsv
import re,glob,os,sys,collections
W=os.path.dirname(os.path.abspath(__file__)); rd=lambda p:dict(l.rstrip('\n').split('\t',1) for l in open(p,encoding='utf-8') if '\t' in l)
R=[('Dark Omens','어둠의 전조','불길한 징조|어둠의 징조'),('Old Haunts','오래된 출몰지','옛 소굴|유령의 옛터'),('Screaming Bell','스크리밍 벨','비명 지르는 종|비명의 종'),('Fortunes of War','전쟁의 운명','전쟁의 행운|전쟁의 운(?!명)'),('Engines of War','전쟁 병기','전쟁의? 기계|전쟁 기계'),('Into the Nest','소굴 속으로','둥지 속으로'),('War Camp','전초기지','전쟁 야영지|전쟁 진영'),('Festering Ground','오염된 땅','곪아가는 땅|곪은 땅'),('A Quiet Drink','조용한 술자리','조용한 한 ?잔'),('Against the Grain','곡류를 거슬러','순리를 거슬러|결을 거슬러'),('Righteous Stand','정의의 저항','정의로운 저항|의로운 저항'),('Tower of Treachery','배신의 탑','배반의 탑'),
('Brachsenbr','브락센브뤼케','브라흐젠브뤼케'),('Waystone','웨이스톤','길잡이 ?돌'),('Keystaff','키스태프','열쇠 ?지팡이'),('Cairn Gate','케언 게이트','케른 문|케른 게이트'),('Shadow Locus','그림자 구심점','그림자 초점'),('Grey Seer','그레이시어','그레이 시어|회색 시어'),('Frother','거품쟁이','게거품 놈|거품 문 놈'),('Bilechemist','담즙술사','바일케미스트|빌레케미스트'),('Plaguebrewer','역병장이','역병 양조꾼|플레이그브루어'),('Ubersreik (Five|5)','우버스라이크 5인조','우버스라이크의? 다섯 영웅|우버스라이크 다섯|우버스라이크 5인방|우버스라이크 파이브'),('Krubersreik','크루버스라이크 5인조','크루버스라이크의? 다섯 영웅|크루버스라이크 다섯|크루버스라이크 5인방'),('wutelgi','우텔기','우트엘기'),('goodfellows','벗들이여','친우들이여'),('Dark Master','어둠의 주인','암흑의 주인'),('Rot-?helm','썩은 투구','롯헬름|롯 헬름'),('Rasknitt','라스크닛','라스크니트'),('Burning Head','불타는 머리','불타는 해골'),('Fire Walk','불꽃 걸음','파이어 워크|불길 걸음'),('Living Bomb','살아있는 폭탄','리빙 밤'),('portal','포탈','차원문|관문'),('Fortunate|Lohner.s Emporium of Wonders','로너의 신비한 상점','로너의 경이의 상점|로너의 놀라운 상점'),('Catrinne','카트린','캐트린|카트리네'),('Tockstadt','톡슈타트','토크슈타트'),('Bright Order','광휘 학파','불의 학파|광휘 교단'),('Rot-?shield','롯 실드','롯실드'),('Bardinsdottir','바딘스도티르','바르딘스도티르'),('Wyr Migdahl','비르 미그달','위르 미그달'),('Mad Dog','미친개 광산','매드 독 광산'),('Trueshot Volley','필중 사격','트루샷 볼리'),('Ensorcelled Reaper','마력 깃든 낫','마법 사신낫'),('Savage','광전사','새비지'),('Athel Lithri','아델 리스리','아텔 리트리|아델 리트리'),('no-tails','꼬리없는-놈들','꼬리-없는 놈들'),('Skarrik','스카릭','스카리크'),('Zharrin','자린','차린')]
P={'을':'를','은':'는','이':'가','과':'와','으로':'로','아':'야','이여':'여','이다':'다','이라':'라','이야':'야','이네':'네','이군':'군','이로군':'로군'}
def fin(c): return (ord(c)-0xAC00)%28 if '가'<=c<='힣' else 0
Q={v:k for k,v in P.items()}
def sub(ko,new,old):
    n=0
    def f(m):
        nonlocal n; n+=1; j=m.group('j') or ''; a=fin(m.group('w')[-1]); b=fin(new[-1])
        if j:
            if j in('으로','로'): j='로' if b in(0,8) else '으로'
            elif bool(a)!=bool(b): j=(Q if b else P).get(j,j)
        return new+j
    return re.sub(r'(?P<w>'+old+r')(?P<j>으로|이로군|로군|이여|이다|이라|이야|이네|이군|을|를|은|는|이|가|과|와|로|아|야|여|다|라|네|군)?(?![가-힣])|(?P<x>(?!))',f,ko) if re.search(old+r'(?:으로|이로군|로군|이여|이다|이라|이야|이네|이군|을|를|은|는|이|가|과|와|로|아|야|여|다|라|네|군)?(?![가-힣])',ko) else re.sub(old,new,ko),n
A={};B={};cnt=collections.Counter()
for f in sorted(glob.glob(W+'/out/*.tsv')):
    n=os.path.basename(f); a=rd(f'{W}/in/{n}'); b=rd(f); A.update(a); B.update({k:v for k,v in b.items() if k in a and v.strip()})
for k in B:
    for t,new,old in R:
        if re.search(t,A[k],re.I) and re.search(old,B[k]): B[k],_=sub(B[k],new,old); cnt[t]+=1
if '//외침//' in ''.join(B.values()): B={k:v.replace('//외침//','').strip() for k,v in B.items()}
miss=[k for k in A if k not in B]; print('원문',len(A),'번역',len(B),'빠짐',len(miss),'통일',sum(cnt.values()),dict(cnt))
bad=[k for k in B if re.search('[ぁ-んァ-ン一-龥а-я]',B[k])]; print('다른 문자 섞임',len(bad),[B[k][:50] for k in bad[:8]])
lon=[k for k in B if len(B[k])>len(A[k])*1.3+15]; print('너무 긴 것',len(lon),[(A[k][:40],B[k][:60]) for k in lon[:4]])
open(os.path.join(W,'..','korean_extra.tsv'),'w',encoding='utf-8',newline='\n').write(''.join(f'{k}\t{B[k]}\n' for k in sorted(B)))
