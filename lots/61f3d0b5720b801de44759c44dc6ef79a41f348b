import sys; sys.path.insert(0,'/tmp/claude-0/s/856564966519/scratchpad/mha')
from vue import *
m=lire('Soldat_Garde_civil.asset'); L=lambda n:np.asarray(Image.open(D+n).convert('RGB')); m['ch'][4]=m['ch'][4]
def go(v,b,f,t,subs,ax=0,sg=-1,z=950,n=600):
    T=[L('Soldat_Garde_m3_diff_%s.jpg'%t),L('Soldat_Garde_m4_diff_%s.jpg'%dict(bleu='terre',ocre='ardoise',vert='terre',terre='ardoise',ardoise='ocre')[t]),L('Soldat_Garde_m5_diff.png'),L('civil_visage_%s.jpg'%v),L('civil_maille_%s.jpg'%b),L('civil_maille_%s.jpg'%f)]
    return rendu(m,subs,ax,sg,z,n,T)
o=Image.new('RGB',(2400,1200))
for i,a in enumerate((('clair','ecru','rouille','bleu',range(6)),('barbu','marine','gris','vert',range(5)),('mat','rouille','gris','ocre',range(5)),('hale','noir','gris','bleu',range(5)))): o.paste(go(*a),(600*i,0))
o.paste(go('clair','ecru','rouille','bleu',range(6),1,1),(0,600)); o.paste(go('barbu','marine','gris','vert',range(5),1,1),(600,600)); o.paste(go('barbu','marine','gris','vert',range(5),0,1),(1200,600)); o.paste(go('clair','ecru','rouille','bleu',range(6),0,-1,-2070),(1800,600)); o.save('r.jpg')
