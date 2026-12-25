"""modeles_forge.py <Resources/Props> <dossier des vues> [noms…]   (sans nom : tout)"""
import sys, os, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from forge import *
from forge import _pose
P, VUES, NOMS = sys.argv[1], sys.argv[2], sys.argv[3:]
os.makedirs(VUES, exist_ok=True); TOUT = {}
def modele(**k):
    def d(f): TOUT[f.__name__] = (f, k); return f
    return d
pi, sin, cos = math.pi, math.sin, math.cos

# ---------------------------------------------------------------- munitions
def balle(c, rot, la, cu, ec=1.):
    n = len(PIECES); e = ec
    tour([(0, .0004 * e), (.0016 * e, .0004 * e), (.0018 * e, 0), (.0044 * e, 0), (.0048 * e, .0004 * e), (.0048 * e, .0011 * e), (.0041 * e, .0014 * e), (.0041 * e, .0021 * e), (.0048 * e, .0027 * e), (.0047 * e, .0185 * e), (.0045 * e, .0192 * e)], la, 20)
    tour([(.0044 * e, .0188 * e), (.0044 * e, .0215 * e), (.0041 * e, .0245 * e), (.0033 * e, .0275 * e), (.0019 * e, .0294 * e), (0, .0299 * e)], cu, 20, lisse=60); return deplace(depuis(n), c, rot)
@modele(tex=1024, tris=11000)
def bh_balles():
    la = acier("laiton", "b08a45", .3, col2="7d5f2c", usure=.3, sous=("d9b56a", 1, .2), rayon=.0008, ech=200); cu = acier("cuivre", "a8683f", .34, col2="6f3f24", usure=.3, sous=("d08e5e", 1, .22), rayon=.0008, ech=200)
    ca = M("carton", "9b8a5e", rug=.85, usure=.7, sous=("c4b594", 0, .9), rayon=.0012, sale=.45, ech=60, relief=.3)
    def et(d, w, h, P): d.rectangle((0, 0, w, h), fill="#7c2f22"); d.rectangle((14, 14, w - 14, h - 14), outline="#e4d7b4", width=5); d.text((w / 2, h * .36), "9 mm", font=P(120), fill="#eadfbe", anchor="mm"); d.text((w / 2, h * .74), "50 CARTOUCHES", font=P(44), fill="#eadfbe", anchor="mm")
    e = image("etiquette", 512, 300, et, rayon=.001)
    X, Y, Z, q = .062, .05, .032, .0011                                  # boîte ouverte, casier plein
    for d, c in (((X, q, Z), (0, -Y / 2, Z / 2)), ((X, q, Z), (0, Y / 2, Z / 2)), ((q, Y, Z), (-X / 2, 0, Z / 2)), ((q, Y, Z), (X / 2, 0, Z / 2)), ((X, Y, q), (0, 0, q))): boite(d, c, ca, .0003, 1)
    boite((X, q, .034), (0, Y / 2 + .012, Z + .0115), ca, .0003, 1, (-46, 0, 0)); boite((X, q, .012), (0, Y / 2 + .0285, Z + .0195), ca, .0003, 1, (20, 0, 0)); decal(.05, .025, (0, -Y / 2 - .0008, .0165), e)
    boite((X - .003, Y - .003, .012), (0, 0, .009), ca, .0004, 1)
    for i in range(5):
        for j in range(4):
            if (i, j) in ((3, 0), (4, 0), (4, 1)): continue
            balle((-X / 2 + .0062 + i * .0124, -Y / 2 + .0065 + j * .0123, .0055), (0, 0, 0), la, cu)
    for x, y, a in ((.044, -.022, 20), (.05, -.004, 75), (-.012, -.04, -100)): balle((x, y, .0048), (90, 0, a), la, cu)
@modele(tex=1024, tris=9000)
def bh_cartouches():
    la = acier("laiton", "b08a45", .32, col2="7d5f2c", usure=.3, sous=("d9b56a", 1, .2), rayon=.0012, ech=150); ro = plastique("tube", "7d1f18", rayon=.0012, col2="5b140f", usure=.5, sous=("a65a50", 0, .6), relief=.02); ca = M("carton", "5c2a20", rug=.8, usure=.8, sous=("a89878", 0, .9), rayon=.0014, sale=.4, relief=.3)
    def et(d, w, h, P): d.rectangle((0, 0, w, h), fill="#d8c48a"); d.rectangle((0, h * .64, w, h), fill="#2b2420"); d.text((w / 2, h * .32), "CAL. 12", font=P(110), fill="#5c1a12", anchor="mm"); d.text((w / 2, h * .82), "CHEVROTINE", font=P(58), fill="#e8dcb8", anchor="mm")
    e = image("etiquette", 512, 300, et, rayon=.0012)
    def cart(c, rot):
        n = len(PIECES); tour([(0, .0006), (.003, .0006), (.0032, 0), (.0112, 0), (.0116, .0006), (.0116, .0016), (.0103, .002), (.0103, .0155), (.0101, .016)], la, 24)
        tour([(.01, .0155), (.01, .064), (.0094, .0668), (.0078, .0672), (.0062, .0655), (0, .0642)], ro, 24, lisse=50)
        for k in range(6): boite((.0062, .0006, .0012), (.0042 * cos(k * pi / 3), .0042 * sin(k * pi / 3), .0657), ro, .0002, 1, (0, 0, k * 60))
        return deplace(depuis(n), c, rot)
    X, Y, Z, q = .108, .05, .062, .0013
    for d, c in (((X, q, Z), (0, -Y / 2, Z / 2)), ((X, q, Z), (0, Y / 2, Z / 2)), ((q, Y, Z), (-X / 2, 0, Z / 2)), ((q, Y, Z), (X / 2, 0, Z / 2)), ((X, Y, q), (0, 0, q))): boite(d, c, ca, .0004, 1)
    boite((X, q, .04), (0, Y / 2 + .018, Z + .008), ca, .0004, 1, (-66, 0, 0)); decal(.084, .042, (0, -Y / 2 - .001, .031), e)
    for i in range(4):
        for j in range(2):
            if (i, j) != (3, 0): cart((-X / 2 + .015 + i * .026, -Y / 2 + .0128 + j * .0244, .001), (0, 0, i * 37))
    cart((.05, -.042, .0118), (90, 0, 62)); cart((-.02, -.05, .0118), (90, 0, -78))

# ---------------------------------------------------------------- composants
@modele(tex=1024, tris=6000)
def bh_batterie():
    n = plastique("bac", "23262a", col2="15171a", rayon=.003, usure=.5, sous=("55585c", 0, .7), poussiere=.35); r = plastique("rouge", "8f1f17", rayon=.002); pb = acier("plomb", "77777a", .55, rayon=.0015, usure=.6); cu = peint("poignee", "1b1d20", rayon=.003)
    def et(d, w, h, P): d.rectangle((0, 0, w, h), fill="#c7a419"); d.rectangle((0, 0, w, h * .3), fill="#17181a"); d.text((w / 2, h * .15), "BATTERIE", font=P(64), fill="#d9b930", anchor="mm"); d.text((w * .3, h * .62), "12 V", font=P(120), fill="#17181a", anchor="mm"); d.text((w * .74, h * .52), "70 Ah", font=P(56), fill="#17181a", anchor="mm"); d.text((w * .74, h * .76), "ACIDE", font=P(44), fill="#8f1f17", anchor="mm")
    e = image("etiq", 640, 320, et, rayon=.003, rayures=.5)
    boite((.24, .165, .15), (0, 0, .075), n, .006); boite((.248, .173, .022), (0, 0, .152), n, .004); boite((.2, .07, .012), (0, .03, .168), n, .003)
    for i in range(5): boite((.004, .003, .12), (-.09 + i * .045, .0835, .07), n, .001, 1)
    for i in range(6): cyl(.0105, .006, (-.082 + i * .033, .03, .176), n, seg=14); boite((.013, .0025, .003), (-.082 + i * .033, .03, .18), n, .0006, 1)
    decal(.17, .085, (0, -.0835, .078), e)
    for x, m in ((-.09, r), (.09, n)): cyl(.018, .01, (x, -.045, .166), m, seg=20); cyl(.0085, .02, (x, -.045, .178), pb, r2=.0075, seg=16)
    boite((.03, .022, .012), (-.09, -.045, .181), pb, .003); boulon((-.108, -.045, .181), .006, pb, "-x"); tube([(-.075, -.045, .182), (-.045, -.06, .2), (-.02, -.09, .17), (-.03, -.1, .1)], .0042, r)
    tube([(-.115, 0, .163), (-.112, 0, .195), (-.06, 0, .214), (.06, 0, .214), (.112, 0, .195), (.115, 0, .163)], .0052, cu, plat=.8)
def roue_dentee(R, dents, ep, trou, mat, c, rot=(0, 0, 0), rayons=0, moyeu=0.):
    k = []; h = R * 2 / dents * 1.1
    for i in range(dents):
        for f, r in ((-.27, R - h), (-.2, R - h * .45), (-.11, R), (.11, R), (.2, R - h * .45), (.27, R - h)): a = 2 * pi * (i + f) / dents; k.append((r * cos(a), r * sin(a)))
    ce = lambda r, x=0, y=0, n=20: [(x + r * cos(2 * pi * i / n), y + r * sin(2 * pi * i / n)) for i in range(n)]; T = [ce(trou)]
    for i in range(rayons): a = 2 * pi * i / rayons; T.append(ce(R * .2, R * .52 * cos(a), R * .52 * sin(a), 14))
    n = len(PIECES); plaque(k, ep, mat, b=ep * .09, trous=T)
    if moyeu: tour([(trou, -ep), (moyeu, -ep), (moyeu, ep), (trou, ep), (trou, -ep)], mat, 24, ferme=False)
    return deplace(depuis(n), c, rot)
@modele(tex=1024, tris=11000)
def bh_engrenages():
    a = acier("acier", "7f7d79", .36, rayon=.0012, usure=.7, rouille=.12, crasse="0f0c08", sale=1., ech=90); l = acier("laiton", "a37d3e", .34, col2="6d5026", rayon=.0012, usure=.6, sous=("d6b169", 1, .22), sale=.9, ech=90)
    roue_dentee(.052, 24, .011, .0085, a, (0, 0, .0062), rayons=5, moyeu=.016); roue_dentee(.03, 15, .01, .006, l, (.068, -.03, .0055), (0, 0, 9), moyeu=.012); roue_dentee(.021, 11, .012, .005, a, (.044, .046, .0165), (28, 12, 0), moyeu=.009); cyl(.0055, .05, (-.05, -.052, .0058), a, "x", seg=16); boulon((-.028, -.052, .0058), .009, a, "x", .006)
@modele(tex=1024, tris=12000)
def bh_pieces():
    a = acier("acier", "77756f", .38, rayon=.0011, usure=.7, rouille=.3, crasse="0f0c08", sale=1., ech=90); l = acier("laiton", "9c783c", .36, col2="6d5026", rayon=.0011, usure=.6, sous=("d6b169", 1, .22), sale=.9, ech=90); n = peint("noir", "2a2b2c", rayon=.0012)
    roue_dentee(.036, 18, .008, .007, a, (-.03, .02, .005), rayons=4, moyeu=.012); roue_dentee(.022, 12, .008, .005, l, (.028, .036, .005), moyeu=.009); helice(.009, .0065, 6.5, .0013, a, (.012, -.04, .0105), axe="x")
    tour([(.0065, -.0045), (.019, -.0045), (.019, .0045), (.0065, .0045), (.0065, -.0045)], a, 30, (.056, -.012, .0052), ferme=False)
    for i in range(9): x = 2 * pi * i / 9; tour([(0, -.003), (.0022, -.0021), (.003, 0), (.0022, .0021), (0, .003)], l, 8, (.056 + .0128 * cos(x), -.012 + .0128 * sin(x), .0098), lisse=80)
    for x, y, r in ((-.06, -.03, 25), (-.035, -.046, 80)):
        n0 = len(PIECES); boulon((0, 0, 0), .0085, a, "z", .006); cyl(.0044, .034, (0, 0, .022), a, seg=14); helice(.0043, .0016, 12, .0006, a, (0, 0, .017), seg=5, n=12); deplace(depuis(n0), (x, y, .0075), (90, 0, r))
    plaque([(.0082 * cos(pi / 3 * i), .0082 * sin(pi / 3 * i)) for i in range(6)], .0065, a, (-.012, -.018, .0035), trous=[[(.0044 * cos(pi / 8 * i), .0044 * sin(pi / 8 * i)) for i in range(16)]], b=.0007); boite((.045, .011, .0025), (.005, .062, .0015), n, .0006, 2, (0, 0, -14))
@modele(tex=512, tris=7000)
def bh_ressort():
    a = acier("acier", "7c7a75", .33, rayon=.0014, usure=.6, rouille=.22, crasse="100c08", sale=.8, ech=80); helice(.0165, .0098, 7, .0027, a, (0, 0, .0205), axe="x", n=26); helice(.0085, .0052, 9, .0013, a, (-.006, -.036, .0098), axe="x", n=18); tube([(.041, -.036, .0098), (.05, -.036, .017), (.056, -.036, .0098), (.05, -.036, .003), (.044, -.036, .008)], .0013, a)
@modele(tex=1024, tris=9000)
def bh_grenade():
    v = peint("vert", "3b4129", rayon=.0022, usure=.7, sous=("8b8980", 1, .4), sale=.8); a = acier("acier", "8a8882", .36, rayon=.001, usure=.5); j = peint("jaune", "a8871d", rayon=.0015, usure=.6)
    pr = [(0, 0), (.013, 0), (.0175, .0018)]; H, R = .062, .0295                                           # corps quadrillé
    n0 = len(PIECES)
    for i in range(6):
        for k in range(10):
            z0, z1 = .004 + i * .0093, .004 + (i + 1) * .0093 - .0014; f = lambda z: R * math.sqrt(max(.05, 1 - ((z - .033) / .04) ** 2)); a0, a1 = 2 * pi * k / 10 + .035, 2 * pi * (k + 1) / 10 - .035
            nappe(lambda u, w: ((f(z0 + (z1 - z0) * w) + .0018 * min(1, 5 * min(u, 1 - u, w, 1 - w))) * cos(a0 + (a1 - a0) * u), (f(z0 + (z1 - z0) * w) + .0018 * min(1, 5 * min(u, 1 - u, w, 1 - w))) * sin(a0 + (a1 - a0) * u), z0 + (z1 - z0) * w), 6, 4, v)
    tour([(0, 0), (.012, 0), (.017, .003)] + [(R * math.sqrt(max(.05, 1 - ((z - .033) / .04) ** 2)) - .0012, z) for z in [.005 + i * .005 for i in range(12)]] + [(.0125, .063), (.0125, .066), (0, .066)], v, 36, lisse=60)
    cyl(.0112, .012, (0, 0, .071), a, seg=20); boite((.015, .018, .014), (0, 0, .083), a, .002)
    tube([(.004, 0, .0915), (.018, 0, .0912), (.0265, 0, .083), (.031, 0, .066), (.0335, 0, .04), (.0325, 0, .022)], .0048, v, seg=12, plat=.28)
    cyl(.0014, .028, (0, 0, .0855), a, "y", seg=8); tube([(.013 * cos(t) + 0, -.0145 + 0 * t, .0735 + .013 * sin(t)) for t in [2 * pi * i / 18 for i in range(18)]], .0011, a, 8, 0, True); cyl(.0302, .004, (0, 0, .0335), j, seg=36, b=.0005)
def carte(col, fonce):
    def f():
        def et(d, w, h, P):
            d.rectangle((0, 0, w, h), fill="#d6d4cc"); d.rectangle((0, 0, w, 96), fill=col); d.text((28, 48), "HELIX", font=P(64), fill="#f2efe6", anchor="lm"); d.text((w - 28, 48), "ACCÈS", font=P(40), fill="#f2efe6", anchor="rm")
            d.rectangle((30, 126, 210, 340), fill="#8b8f92"); d.ellipse((84, 160, 156, 240), fill="#3f4346"); d.pieslice((54, 246, 186, 420), 180, 360, fill="#3f4346"); d.rectangle((30, 340, 210, 420), fill="#d6d4cc")
            for i, t in enumerate(("PERSONNEL", "RECHERCHE", "NIVEAU 0" + {"#8d1f18": "3", "#1c4b86": "2", "#2c6b34": "1"}[col])): d.text((240, 150 + i * 58), t, font=P(38), fill="#26282a", anchor="lm")
            for i in range(46): d.rectangle((240 + i * 8, 340, 240 + i * 8 + (2 if (i * 7) % 5 < 3 else 5), 392), fill="#1b1c1d")
            d.rectangle((0, h - 22, w, h), fill=fonce)
        e = image("carte", 640, 410, et, rayon=.0012, rug=.38, rayures=.7, sale=.3, usure=.2); b = plastique("bord", "cfccc2", rayon=.001, rug=.4); c = plastique("pochette", "2b2d30", rayon=.001); s = tissu("sangle", "23262b", 1800., .5, rayon=.001, sale=.3); a = acier("pince", "8d8b86", .32, rayon=.001)
        boite((.086, .0022, .054), (0, 0, .027), b, .001); decal(.0846, .0526, (0, -.0012, .027), e); boite((.09, .0024, .058), (0, .0018, .027), c, .001); boite((.016, .003, .01), (0, .001, .061), c, .001)
        tube([(0, .001, .063), (0, .001, .0705), (.002, .003, .078), (.012, .006, .09), (.03, .006, .094), (.046, .004, .088), (.058, .003, .072), (.062, .002, .05), (.058, .002, .026)], .0055, s, 10, plat=.16); boite((.011, .005, .012), (0, .001, .07), a, .0012); deplace(PIECES, (0, 0, 0), (-90, 0, 0))
    return f
for c, h, g in (("rouge", "#8d1f18", "#4a100c"), ("bleue", "#1c4b86", "#0d2745"), ("verte", "#2c6b34", "#14361a")): TOUT["bh_carte_" + c] = (carte(h, g), dict(tex=1024, tris=3500))

# ---------------------------------------------------------------- caisses et boîtiers
def fermoir(x, y, z, a, e=1.):
    boite((.05 * e, .012 * e, .05 * e), (x, y, z + .03 * e), a, .003 * e); boite((.036 * e, .016 * e, .046 * e), (x, y - .006 * e, z - .012 * e), a, .004 * e); tube([(x - .017 * e, y - .012 * e, z + .012 * e), (x - .017 * e, y - .012 * e, z + .04 * e), (x + .017 * e, y - .012 * e, z + .04 * e), (x + .017 * e, y - .012 * e, z + .012 * e)], .003 * e, a, 8, 3)
def caisse_dure(L, l, H, col, col2, etiq, haut=.28, nerv=5, equ=True):
    """malle de transport : nervures, cornières rivetées, fermoirs à levier, poignées rabattues"""
    p = peint("coque", col, col2=col2, rayon=.006, usure=.8, rouille=.12, poussiere=.45, sous=("8b8a86", 1, .4)); a = acier("acier", "7a7873", .45, rayon=.004, usure=.6, rouille=.3); n = plastique("joint", "17181a", rayon=.003); c = peint("noir", "26282a", rayon=.004)
    hb = H * (1 - haut) - .012; boite((L - .03, l - .03, hb), (0, 0, hb / 2 + .02), p, .014, 3, bosse=.002, decoupe=.2); boite((L - .036, l - .036, .014), (0, 0, hb + .025), n, .002); hh = H * haut - .01; boite((L - .02, l - .02, hh), (0, 0, hb + .032 + hh / 2), p, .018, 3, bosse=.002, decoupe=.2)
    for i in range(nerv):
        x = -L / 2 + L * (i + .5) / nerv
        for y in (-1, 1): boite((L / nerv * .34, .02, hb * .72), (x, y * (l / 2 - .014), hb * .5 + .02), p, .008, 2)
        boite((L / nerv * .34, l * .78, .016), (x, 0, H + .002), p, .007, 2)
    if equ:
        for x in (-1, 1):
            for y in (-1, 1):
                for z in (.055, H - .045): boite((.1, .1, .1), (x * (L / 2 - .047), y * (l / 2 - .047), z), a, .012, 3); [rivet((x * (L / 2 - .07 + .045 * k), y * (l / 2 + .003), z), .006, a, "y" if y > 0 else "-y") for k in (0, 1)]
    for x in (-.28, .28): fermoir(x * L, -l / 2 - .004, hb + .028, a, 1.5)
    for s in (-1, 1): boite((.012, .16, .07), (s * (L / 2 - .006), 0, hb * .66), a, .004); tube([(s * (L / 2 + .003), -.06, hb * .7), (s * (L / 2 + .022), -.058, hb * .6), (s * (L / 2 + .024), 0, hb * .56), (s * (L / 2 + .022), .058, hb * .6), (s * (L / 2 + .003), .06, hb * .7)], .009, c)
    for x in (-1, 1): boite((.09, l * .9, .024), (x * L * .34, 0, .012), n, .006)
    decal(etiq[1], etiq[2], (etiq[3], -l / 2 - .0055, etiq[4]), etiq[0]); return p, a, n, c, hb
@modele(tex=2048, tris=14000)
def bh_caisse_elite():
    def et(d, w, h, P): d.rectangle((0, 0, w, h), fill="#b98b12"); [d.polygon([(x, 0), (x + 40, 0), (x + 40 - 70, 70), (x - 70, 70)], fill="#16150f") for x in range(0, w + 80, 80)]; d.text((w / 2, h * .45), "HELIX", font=P(150), fill="#16150f", anchor="mm"); d.text((w / 2, h * .74), "MATÉRIEL SENSIBLE", font=P(60), fill="#16150f", anchor="mm")
    p, a, n, c, hb = caisse_dure(1.12, .6, .62, "33362f", "20231e", (image("etiq", 768, 400, et, rayon=.006, usure=.6, rayures=.8), .34, .175, 0, .25)); boite((.13, .03, .1), (.4, -.305, .2), c, .006); cyl(.011, .01, (.375, -.322, .225), MATS["joint"], "y"); [boite((.018, .006, .014), (.38 + .024 * (i % 3), -.321, .2 - .02 * (i // 3)), a, .002, 1) for i in range(6)]
@modele(tex=2048, tris=15000)
def bh_caisse_verrouillee():
    def et(d, w, h, P): d.rectangle((0, 0, w, h), fill="#4a5038"); d.text((w / 2, h * .3), "LOT 7-C", font=P(120), fill="#cfc9ae", anchor="mm"); d.text((w / 2, h * .68), "OUVERTURE CODÉE", font=P(66), fill="#cfc9ae", anchor="mm"); d.rectangle((10, 10, w - 10, h - 10), outline="#cfc9ae", width=6)
    p, a, n, c, hb = caisse_dure(1.3, .84, .74, "4a5038", "2f3424", (image("etiq", 768, 360, et, rayon=.006, usure=.8, rayures=.8), .42, .2, -.3, .3), .24, 6)
    boite((.36, .26, .035), (.18, -.05, .775), c, .006); boite((.33, .22, .008), (.18, -.05, .794), n, .003); [boite((.026, .02, .008), (.05 + i * .029, -.115 + j * .026, .801), c, .003, 1) for i in range(10) for j in range(4)]
    def ec(d, w, h, P): d.rectangle((0, 0, w, h), fill="#07130d"); d.text((20, 40), "VERROU ACTIF", font=P(46), fill="#4fae72", anchor="lm"); d.text((w / 2, h * .55), "15:00", font=P(150), fill="#67d590", anchor="mm"); d.rectangle((20, h - 44, w - 20, h - 22), outline="#4fae72", width=3)
    n0 = len(PIECES); boite((.36, .02, .25), (0, 0, .125), c, .006); decal(.32, .21, (0, -.0105, .128), image("ecran", 512, 336, ec, rayon=.003, rug=.2, sale=.25, usure=0, poussiere=.1)); deplace(depuis(n0), (.18, .085, .785), (-14, 0, 0)); tube([(.36, .02, .78), (.44, .05, .775), (.5, -.1, .765), (.52, -.3, .77), (.52, -.425, .7), (.52, -.43, .56)], .007, n)
@modele(tex=1024, tris=9000)
def bh_caisse_vivres():
    b = plastique("bac", "3f5a66", col2="2f454e", rayon=.004, usure=.6, sous=("8fa3aa", 0, .7), poussiere=.35); w = plastique("couvercle", "b9b5a8", col2="98937f", rayon=.004, poussiere=.5, sale=.8); a = acier("acier", "8a8883", .4, rayon=.002, rouille=.3); n = plastique("noir", "202224", rayon=.003)
    def et(d, w, h, P): d.rectangle((0, 0, w, h), fill="#cfc6a4"); d.rectangle((0, 0, w, h * .24), fill="#8c2b1e"); d.text((w / 2, h * .12), "SECOURS CIVIL", font=P(54), fill="#efe6c8", anchor="mm"); d.text((w / 2, h * .48), "RATIONS", font=P(104), fill="#26221a", anchor="mm"); d.text((w / 2, h * .78), "24 REPAS · 3 JOURS", font=P(44), fill="#26221a", anchor="mm")
    boite((.6, .36, .31), (0, 0, .165), b, .022, 3, effile=(1.06, 1.08)); boite((.67, .43, .03), (0, 0, .325), b, .01); boite((.68, .44, .07), (0, 0, .375), w, .018, 3); boite((.58, .34, .014), (0, 0, .414), w, .006)
    for i in range(4): boite((.5, .012, .006), (0, -.12 + .08 * i, .423), w, .002, 1)
    for s in (-1, 1): boite((.03, .16, .05), (s * .325, 0, .27), n, .01); tube([(s * .335, -.06, .285), (s * .365, -.055, .25), (s * .367, 0, .243), (s * .365, .055, .25), (s * .335, .06, .285)], .009, n)
    for x in (-.2, .2): fermoir(x, -.215, .33, a, 1.05); boite((.05, .02, .03), (x, .215, .35), a, .004)
    n0 = len(PIECES); decal(.26, .155, (0, 0, 0), image("etiq", 640, 380, et, rayon=.003, usure=.5, rayures=.5)); deplace(depuis(n0), (0, -.1885, .165), (-2.4, 0, 0)); cyl(.013, .02, (.24, -.19, .05), n, "y")
@modele(tex=2048, tris=15000)
def bh_largage():
    w = bois("bois", "8c7350", "5a4227", .9, "X", rayon=.004, poussiere=.3); wz = bois("montant", "80684a", "4e3a23", .9, "Z", rayon=.004, poussiere=.3); s = tissu("sangle", "4c5138", 420., .5, rayon=.004, sale=.6); a = acier("acier", "7a7873", .45, rayon=.003, usure=.6, rouille=.25); r = peint("rouge", "8a231a", rayon=.004)
    def et(d, w, h, P): d.rectangle((0, 0, w, h), fill="#7d6746"); d.text((w / 2, h * .34), "LARGAGE", font=P(130), fill="#1c1710", anchor="mm"); d.text((w / 2, h * .7), "HAUT  ▲  400 KG", font=P(66), fill="#1c1710", anchor="mm")
    e = image("pochoir", 768, 360, et, rayon=.004, usure=.9, sous=("8c7350", 0, .8), sale=.5)
    for y in (-.38, 0, .38): boite((1.02, .1, .09), (0, y, .045), w, .006)
    boite((.94, .94, .82), (0, 0, .52), w, .004)
    for k in range(4):
        n0 = len(PIECES)
        for i in range(6): boite((.94, .02, .128), (0, -.478, .165 + i * .137), w, .004, 2, (0, 0, 0))
        for x in (-.45, .45): boite((.09, .026, .84), (x, -.498, .51), wz, .004)
        [rivet((x, -.512, .165 + i * .137 + z), .006, a, "-y") for x in (-.45, .45) for i in range(6) for z in (-.03, .03)]
        if k in (0, 2): decal(.5, .234, (0, -.4895, .57), e)
        deplace(depuis(n0), (0, 0, 0), (0, 0, 90 * k))
    for i in range(7): boite((1.0, .13, .022), (0, -.435 + i * .145, .945), w, .004)
    for x in (-.25, .25):
        for y in (-1, 1): boite((.06, .006, .95), (x, y * .518, .485), s, .002)
        boite((.06, 1.04, .006), (x, 0, .962), s, .002); boite((.085, .02, .06), (x, -.527, .74), a, .005); boite((.05, .024, .014), (x, -.533, .755), a, .003)
    boite((1.04, .06, .006), (0, .2, .964), s, .002); boite((1.04, .06, .006), (0, -.2, .964), s, .002)
    so = roche(.3, 3, tissu("toile", "7a7d62", 300., .6, rayon=.006, sale=.5, poussiere=.3), (0, 0, 1.02), 4, 3, (1, .8, .42), .1); [tube([(x, .22 * k, .98), (x * .8, .14 * k, 1.12), (x * .6, 0, 1.155), (x * .8, -.14 * k, 1.12), (x, -.22 * k, .98)], .007, s) for x, k in ((-.18, 1), (.18, 1))]; cyl(.03, .2, (.4, -.36, .99), r, "x"); cyl(.026, .03, (.51, -.36, .99), a, "x")
@modele(tex=1024, tris=7000)
def bh_lecteur():
    c = peint("coffret", "3a3d40", rayon=.0025, rug=.5, usure=.8, sale=.7); n = plastique("noir", "17181a", rayon=.0015, rug=.35); a = acier("acier", "8a8883", .34, rayon=.0012, usure=.4); t = plastique("touche", "aaa698", rayon=.0012, sale=.8, usure=.1)
    def ec(d, w, h, P): d.rectangle((0, 0, w, h), fill="#160806"); d.text((w / 2, h / 2), "CARTE", font=P(110), fill="#d2452c", anchor="mm")
    boite((.12, .04, .2), (0, 0, .1), c, .007, 3); boite((.108, .008, .186), (0, -.021, .1), c, .004); boite((.094, .006, .034), (0, -.026, .166), n, .003); decal(.084, .026, (0, -.0292, .166), image("ecran", 384, 120, ec, rayon=.002, rug=.18, sale=.2, usure=0, rayures=.3))
    boite((.088, .022, .018), (0, -.03, .125), n, .004); boite((.07, .004, .0035), (0, -.0405, .127), a, .001, 1)
    for i in range(12): x, z = -.027 + .027 * (i % 3), .098 - .0205 * (i // 3); boite((.021, .008, .0155), (x, -.0265, z), t, .0025, 2)
    def ch(k):
        def f(d, w, h, P): d.rectangle((0, 0, w, h), fill="#aaa698"); d.text((w / 2, h / 2), k, font=P(52), fill="#1c1c1a", anchor="mm")
        return f
    for i, k in enumerate("123456789C0V"): decal(.0125, .0095, (-.027 + .027 * (i % 3), -.0307, .098 - .0205 * (i // 3)), image("t" + k, 84, 64, ch(k), rayon=.0012, sale=.7, usure=0, fond="#aaa698"))
    [boulon((x, -.0255, z), .0032, a, "-y", .002) for x in (-.048, .048) for z in (.013, .187)]; tour([(.0045, 0), (.004, .003), (0, .0042)], peint("voyant", "9c2a1b", usure=0, rouille=0, sale=0, rug=.2), 14, (.041, -.0252, .147), (90, 0, 0), 80); tube([(0, .012, .198), (0, .012, .215), (0, .018, .235), (0, .02, .26)], .005, n)

def pupitre_base(titre, col, col2):
    c = peint("coffret", col, col2=col2, rayon=.006, usure=.8, rouille=.25, poussiere=.4, sale=.8); n = plastique("noir", "1b1c1e", rayon=.003); a = acier("acier", "85837e", .38, rayon=.003, rouille=.25); r = plastique("rouge", "9b2218", rayon=.004, usure=.3); v = plastique("vert", "2f6b35", rayon=.003, usure=.3); g = peint("gris", "55575a", rayon=.004)
    prof = [(-.3, 0), (.3, 0), (.3, 1.02), (.12, 1.02), (-.3, .78)]; plaque([(y, z) for y, z in prof], .9, c, (0, 0, .05), (90, 0, 90), .012); boite((.94, .64, .06), (0, 0, .03), g, .008); boite((.82, .012, .5), (0, -.305, .43), c, .006); [cyl(.008, .05, (x, -.316, .43 + z), a, seg=10) for x in (-.4,) for z in (-.18, .18)]; tube([(.33, -.312, .38), (.33, -.34, .39), (.33, -.34, .47), (.33, -.312, .48)], .007, a, 8, 3)
    [boite((.3, .014, .008), (-.12, -.312, .27 + i * .022), n, .002, 1) for i in range(5)]
    n0 = len(PIECES)
    def ec(d, w, h, P):
        d.rectangle((0, 0, w, h), fill="#0b130c"); d.text((22, 34), titre, font=P(38), fill="#86b65a", anchor="lm"); [d.line([(20 + i * 12, 170 - 60 * sin(i * .31) * (1 - i / 80)), (32 + i * 12, 170 - 60 * sin((i + 1) * .31) * (1 - (i + 1) / 80))], fill="#9ed068", width=5) for i in range(38)]; [d.line([(20, y), (w - 20, y)], fill="#24391c") for y in range(70, h - 20, 40)]; d.text((w - 20, h - 26), "PRÊT", font=P(34), fill="#86b65a", anchor="rm")
    boite((.84, .4, .012), (0, 0, 0), g, .004); boite((.32, .24, .02), (-.22, .03, .008), n, .006); decal(.28, .2, (-.22, .03, .0186), image("ecran", 512, 366, ec, rayon=.004, rug=.18, usure=0, sale=.25, rayures=.2, poussiere=.2), (0, 0, 0))
    for i in range(3): x = .06 + i * .105; cyl(.036, .014, (x, .1, .012), n, seg=28); 
    def ca(d, w, h, P):
        d.rectangle((0, 0, w, h), fill="#111"); d.ellipse((4, 4, w - 4, h - 4), fill="#d8d3c0"); [d.line([(w / 2 + 90 * cos(t), h / 2 - 90 * sin(t)), (w / 2 + 108 * cos(t), h / 2 - 108 * sin(t))], fill="#222", width=5) for t in [pi * (1.25 - 1.5 * i / 10) for i in range(11)]]; d.line([(w / 2, h / 2), (w / 2 - 66, h / 2 - 50)], fill="#9b2218", width=7); d.ellipse((w / 2 - 12, h / 2 - 12, w / 2 + 12, h / 2 + 12), fill="#222"); d.text((w / 2, h * .72), "BAR", font=P(32), fill="#222", anchor="mm")
    kad = image("cadran", 256, 256, ca, rayon=.003, usure=0, rug=.25, sale=.3)
    for i in range(3): decal(.05, .05, (.06 + i * .105, .1, .0196), kad, (0, 0, 0))
    for i, m in enumerate((v, r, n, n, v, n)): x = .03 + i * .058; cyl(.016, .01, (x, .015, .01), a, seg=18); cyl(.012, .014, (x, .015, .018), m, seg=18, b=.003)
    for i in range(4): x = .05 + i * .08; cyl(.009, .008, (x, -.06, .01), a, seg=12); cyl(.0035, .04, (x, -.052, .03), a, (-18, 0, 0), 10, .001, .0055)
    cyl(.034, .016, (.33, -.13, .014), peint("alerte", "b08c17", rayon=.004), seg=24); cyl(.026, .026, (.33, -.13, .034), r, seg=24, b=.008); [boulon((x, y, .006), .007, a) for x in (-.4, .4) for y in (-.18, .18)]
    deplace(depuis(n0), (0, -.09, .955), (29.7, 0, 0)); return c, n, a, r, v, g
@modele(tex=2048, tris=15000)
def bh_pupitre():
    c, n, a, r, v, g = pupitre_base("EXCAVATRICE 3", "b08a1c", "8a6812"); tour([(.05, 0), (.05, .03), (.036, .04), (.036, .11), (.028, .125), (0, .128)], peint("gyro", "b5561a", rayon=.004, usure=.1, rouille=0, rug=.25), 20, (.33, .2, 1.07)); [tube([(-.35 + k * .05, .28, .3), (-.35 + k * .05, .36, .28), (-.35 + k * .06, .38, .1), (-.35 + k * .08, .42, .02)], .014, n) for k in range(3)]
@modele(tex=2048, tris=15000)
def bh_table_recherche():
    c = peint("tole", "5b6468", col2="444c50", rayon=.004, usure=.8, rouille=.2, sale=.7, poussiere=.3); a = acier("inox", "9a9893", .3, rayon=.003, sale=.5, usure=.3, rayures=.5); n = plastique("noir", "1c1d1f", rayon=.002); v = plastique("verre", "7e938c", rayon=.001, rug=.08, usure=0, sale=.3); r = plastique("rouge", "9b2218", rayon=.002); w = M("papier", "c9c2ab", rug=.9, rayon=.001, sale=.3, usure=.2)
    boite((1.4, .7, .035), (0, 0, .87), a, .005); boite((1.36, .03, .1), (0, .34, .93), a, .005)
    for x in (-.65, .65):
        for y in (-.3, .3): boite((.045, .045, .85), (x, y, .425), c, .005)
    boite((1.3, .6, .02), (0, 0, .2), c, .004); boite((.42, .56, .5), (.42, 0, .6), c, .006); [(boite((.39, .012, .145), (.42, -.285, .43 + i * .163), c, .005), tube([(.36, -.291, .44 + i * .163), (.36, -.312, .44 + i * .163), (.48, -.312, .44 + i * .163), (.48, -.291, .44 + i * .163)], .005, a, 8, 2)) for i in range(3)]
    # microscope
    n0 = len(PIECES); boite((.16, .21, .03), (0, 0, .015), n, .008); boite((.045, .05, .25), (0, .07, .15), c, .012); boite((.12, .13, .012), (0, -.02, .115), n, .003); boite((.05, .14, .05), (0, 0, .28), c, .012); cyl(.03, .035, (0, -.03, .235), a, seg=20); [cyl(.009, .05, (.014 * k, -.03 - .008 * abs(k), .2), a, (0, -14 * k, 0), 14) for k in (-1, 0, 1)]
    [cyl(.013, .11, (.03 * k, -.06, .345), n, (38, 0, 0), 16) for k in (-1, 1)]; [cyl(.02, .02, (.035 * k, .07, .12), n, "x", 18) for k in (-1, 1)]; deplace(depuis(n0), (-.38, .05, .888), (0, 0, 14))
    n0 = len(PIECES); boite((.24, .07, .012), (0, 0, .006), a, .003); boite((.24, .07, .006), (0, 0, .075), a, .002); [boite((.012, .06, .08), (x, 0, .042), a, .002) for x in (-.114, .114)]; [(tour([(0, 0), (.006, .002), (.0085, .008), (.0085, .118), (.0095, .12)], v, 12, (-.08 + i * .032, 0, .014)), cyl(.0078, .045, (-.08 + i * .032, 0, .04), (r, MATS["papier"], n)[i % 3], seg=10)) for i in range(6)]; deplace(depuis(n0), (0, .16, .888), (0, 0, -6))
    for x, y, h in ((.12, -.05, .09), (.2, .08, .13)): tour([(0, .002), (h * .42, 0), (h * .45, .008), (h * .16, h * .72), (h * .15, h), (h * .19, h * 1.04)], v, 22, (x, y, .888), ferme=False); tour([(0, .004), (h * .4, .004), (h * .34, h * .22), (0, h * .22)], peint("liquide", "7b6a1f", usure=0, rouille=0, rug=.1, sale=0) if x < .15 else peint("liquide2", "2d5b63", usure=0, rouille=0, rug=.1, sale=0), 18, (x, y, .888))
    def fe(d, w, h, P): d.rectangle((0, 0, w, h), fill="#cfc8b0"); d.text((30, 50), "ESSAI N°14", font=P(46), fill="#2b2a26", anchor="lm"); [d.line([(30, 110 + i * 32), (w - 40 - (i * 53) % 150, 110 + i * 32)], fill="#5c5a52", width=5) for i in range(12)]
    f = image("feuille", 420, 560, fe, rayon=.001); [decal(.21, .28, (x, y, .8895 + k * .0012), f, (0, 0, q)) for k, (x, y, q) in enumerate(((-.12, -.16, 12), (-.05, -.18, -9)))]; boite((.3, .2, .16), (.46, .1, .97), c, .008); boite((.16, .01, .09), (.42, -.005, .985), n, .003); [cyl(.012, .012, (.55, -.004, .94 + i * .035), n, "y", 14) for i in range(3)]
    tube([(.62, .25, .89), (.62, .27, 1.2), (.55, .2, 1.36), (.38, .05, 1.36)], .009, n); tour([(.018, 0), (.03, -.02), (.075, -.075), (.078, -.08)], c, 22, (.36, .03, 1.37), (22, -10, 0), ferme=False)

# ---------------------------------------------------------------- mobilier de survie
def etau(c, a, p, rot=0):
    n = len(PIECES); cyl(.05, .02, (0, 0, .01), p, seg=20); boite((.09, .1, .05), (0, 0, .045), p, .01); boite((.13, .05, .075), (0, .02, .1), p, .01); boite((.13, .035, .07), (0, -.065, .1), p, .01); [boite((.12, .008, .022), (0, y, .132), a, .002) for y in (-.045, -.008)]
    cyl(.012, .16, (0, -.12, .085), a, "y", 14); cyl(.017, .022, (0, -.2, .085), a, "y", 14); cyl(.005, .13, (0, -.2, .085), a, "x", 10); [cyl(.009, .01, (x, -.2, .085), a, "x", 10) for x in (-.066, .066)]; return deplace(depuis(n), c, (0, 0, rot))
def etabli_bois(L, l, H, ep=.045, n_pl=4):
    pl = bois("plateau", "7a5c3c", "3f2b19", .8, "X", rayon=.005, usure=.7, poussiere=.25); pz = bois("pied", "67492e", "38261a", .8, "Z", rayon=.005, usure=.6); py = bois("trav", "67492e", "38261a", .8, "Y", rayon=.005); a = acier("acier", "72706b", .45, rayon=.003, rouille=.4, usure=.6)
    for i in range(n_pl): boite((L + random.uniform(-.015, .01), l / n_pl - .004, ep), (random.uniform(-.004, .004), -l / 2 + l / n_pl * (i + .5), H - ep / 2 + random.uniform(-.002, .002)), pl, .005, 2)
    for x in (-1, 1):
        for y in (-1, 1): boite((.085, .085, H - ep), (x * (L / 2 - .09), y * (l / 2 - .07), (H - ep) / 2), pz, .007)
        boite((.045, l - .06, .1), (x * (L / 2 - .09 - .065), 0, H - ep - .055), py, .005); boite((.045, l - .06, .08), (x * (L / 2 - .09 - .065), 0, .2), py, .005); [boulon((x * (L / 2 - .046), y * (l / 2 - .07), z), .011, a, "x" if x > 0 else "-x") for y in (-1, 1) for z in (.2, H - ep - .055)]
    for y in (-1, 1): boite((L - .1, .035, .11), (0, y * (l / 2 - .02), H - ep - .058), pl, .005)
    for i in range(4): boite((L - .24, l / 4 - .02, .022), (0, -l / 2 + .02 + l / 4 * (i + .45), .252), pl, .004)
    return pl, pz, py, a
def marteau(c, rot, a, w):
    n = len(PIECES); boite((.028, .1, .028), (0, .02, 0), a, .005); boite((.012, .05, .024), (0, -.045, 0), a, .004, effile=(1, 1)); tube([(0, .02, -.01), (0, .02, -.12), (0, .024, -.22), (0, .02, -.29)], [.0095, .009, .0125, .012], w, 10, plat=1.3); return deplace(depuis(n), c, rot)
def cle(c, rot, a, L=.2):
    n = len(PIECES); k = [(-.007, 0), (-.007, L), (.007, L), (.007, 0)]; plaque(k, .006, a, b=.0015); plaque([(.02 * cos(t), .02 * sin(t)) for t in [2 * pi * i / 20 for i in range(20)]], .008, a, (0, -.01, 0), trous=[[(.011 * cos(t), .011 * sin(t)) for t in [2 * pi * i / 6 for i in range(6)]]], b=.0012); plaque([(-.02, .012), (-.022, -.012), (-.01, -.022), (.01, -.022), (.022, -.012), (.02, .012), (.01, .018), (.009, -.004), (-.009, -.004), (-.01, .018)], .008, a, (0, L + .014, 0), b=.0012); return deplace(depuis(n), c, rot)
@modele(tex=2048, tris=14000)
def bh_etabli():
    pl, pz, py, a = etabli_bois(1.7, .72, .88); p = peint("etau", "3b4a55", rayon=.004, rouille=.35); etau((-.6, -.2, .88), a, p, 0); marteau((.3, -.1, .895), (90, 0, 65), a, pl); cle((.5, .12, .885), (0, 0, 40), a); cle((.6, .08, .885), (0, 0, 52), a, .16)
    n = len(PIECES); boite((.62, .002, .11), (0, 0, .055), a, .0005, 1); boite((.13, .026, .12), (.36, 0, .06), pl, .012); deplace(depuis(n), (-.1, .15, .884), (90, 0, -12))
    r = peint("rouge", "7c1f17", rayon=.004, rouille=.3); boite((.42, .2, .16), (.35, .02, .345), r, .012); boite((.43, .21, .05), (.35, .02, .45), r, .014); tube([(.22, .02, .47), (.24, .02, .52), (.46, .02, .52), (.48, .02, .47)], .009, a, 8, 3); [cyl(.045, .13, (-.5 + i * .11, .05, .328), a, seg=20) for i in range(2)]; boite((.3, .22, .1), (-.12, .03, .313), pl, .004)
@modele(tex=2048, tris=15000)
def bh_etabli_2():
    p = peint("tole", "39505a", col2="2a3b43", rayon=.005, usure=.8, rouille=.3, poussiere=.3); a = acier("acier", "7d7b76", .4, rayon=.003, rouille=.25, usure=.5); pl = bois("plateau", "80623f", "463019", .8, "X", rayon=.005, usure=.7); n = plastique("noir", "1d1e20", rayon=.003); r = peint("rouge", "8a231a", rayon=.004)
    boite((1.72, .74, .05), (0, 0, .875), pl, .006); boite((1.74, .02, .055), (0, -.375, .875), a, .003)
    for x in (-.62, .62):
        boite((.44, .66, .8), (x, .01, .45), p, .006)
        for i, h in enumerate((.13, .13, .19, .24)): z = .81 - sum((.13, .13, .19, .24)[:i]) - h / 2; boite((.41, .016, h - .012), (x, -.33, z), p, .004); tube([(x - .09, -.336, z + .01), (x - .09, -.36, z + .01), (x + .09, -.36, z + .01), (x + .09, -.336, z + .01)], .006, a, 8, 2)
    boite((.8, .6, .02), (0, .03, .22), a, .003); boite((.36, .3, .26), (.12, .02, .36), r, .01); boite((1.7, .025, .62), (0, .36, 1.22), p, .004)
    for x in range(19): [cyl(.005, .003, (-.81 + x * .09, .3465, .99 + z * .1), n, "y", 8, 0) for z in range(5)]
    marteau((-.55, .325, 1.42), (0, 0, 90), a, pl); [cle((-.36 + i * .075, .335, 1.42 - .17 - i * .008), (90, 0, 0), a, .16 - i * .018) for i in range(5)]; [(tour([(.0035, 0), (.0035, .11), (.002, .125)], a, 10, (.08 + i * .06, .325, 1.18)), cyl(.013, .09, (.08 + i * .06, .325, 1.35), (r, n, p)[i % 3], seg=12, b=.004)) for i in range(5)]
    n0 = len(PIECES); boite((.55, .002, .1), (0, 0, 0), a, .0006, 1); boite((.12, .026, .12), (.33, 0, 0), pl, .014); deplace(depuis(n0), (.52, .33, 1.06), (0, 6, 0)); etau((-.62, -.22, .9), a, p); n0 = len(PIECES)      # perceuse à colonne
    boite((.22, .3, .03), (0, 0, .015), p, .006); cyl(.026, .62, (0, .09, .33), a, seg=18); boite((.16, .16, .018), (0, -.03, .24), a, .003); boite((.13, .3, .13), (0, .01, .58), p, .02, 3); cyl(.05, .1, (0, .12, .69), n, seg=20); cyl(.014, .1, (0, -.09, .48), a, seg=14); cyl(.018, .035, (0, -.09, .425), n, seg=14); cyl(.004, .07, (0, -.09, .385), a, seg=8)
    [tube([(.066, -.05, .56), (.09, -.05 + .11 * cos(t), .56 + .11 * sin(t))], .005, a, 8, 0) for t in (.5, 2.6, 4.7)]; [cyl(.011, .02, (.093, -.05 + .115 * cos(t), .56 + .115 * sin(t)), n, "x", 12) for t in (.5, 2.6, 4.7)]; deplace(depuis(n0), (.1, .08, .9)); cle((-.2, -.18, .905), (0, 0, 70), a)
@modele(tex=2048, tris=15000)
def bh_etabli_3():
    a = acier("inox", "95938d", .32, rayon=.003, usure=.4, rayures=.6, rouille=.1); p = peint("machine", "4c5a4b", col2="37433a", rayon=.006, usure=.8, rouille=.2, poussiere=.25); n = plastique("noir", "1b1c1e", rayon=.003); r = plastique("rouge", "9b2218", rayon=.003); g = peint("gris", "6a6d6e", rayon=.004)
    boite((1.38, .92, .06), (0, 0, .86), a, .008); [boite((.09, .09, .83), (x, y, .415), g, .008) for x in (-.6, .6) for y in (-.38, .38)]; boite((1.2, .76, .03), (0, 0, .2), g, .005); [boite((1.2, .05, .09), (0, y, .78), g, .006) for y in (-.38, .38)]
    # tour à métaux
    boite((1.05, .2, .1), (-.08, .16, .94), p, .012); [boite((.98, .024, .02), (-.05, .16 + y, 1.0), a, .004) for y in (-.06, .06)]; boite((.3, .28, .26), (-.45, .16, 1.13), p, .03, 3); cyl(.075, .06, (-.265, .16, 1.15), a, "x", 28, .006); [boite((.05, .022, .05), (-.225, .16 + .045 * cos(t), 1.15 + .045 * sin(t)), a, .004, 2, (math.degrees(t), 0, 0)) for t in (1.57, 3.67, 5.76)]
    cyl(.016, .3, (-.1, .16, 1.15), a, "x", 16); boite((.12, .16, .13), (.36, .16, 1.08), p, .014); cyl(.03, .16, (.3, .16, 1.15), a, "x", 18); tour([(.012, 0), (.012, .03), (0, .055)], a, 14, (.22, .16, 1.15), (0, -90, 0)); boite((.17, .27, .035), (.06, .13, 1.03), a, .006); boite((.09, .12, .05), (.06, .1, 1.07), a, .006); boite((.02, .09, .018), (.03, .15, 1.115), n, .002); cyl(.045, .016, (.06, -.03, 1.03), a, "y", 22); cyl(.008, .04, (.09, -.05, 1.05), n, "y", 10); cyl(.05, .016, (.44, .16, 1.15), a, "x", 22); cyl(.008, .04, (.465, .19, 1.17), n, "x", 10)
    [cyl(.014, .012, (-.52 + i * .05, .013, 1.2), (r, n, n)[i], "y", 14) for i in range(3)]; boite((.14, .006, .06), (-.45, .016, 1.11), n, .002)
    n0 = len(PIECES)                                                                       # poste de contrôle
    def ec(d, w, h, P): d.rectangle((0, 0, w, h), fill="#081019"); [d.line([(x, 0), (x, h)], fill="#13283a", width=2) for x in range(0, w, 32)]; [d.line([(0, y), (w, y)], fill="#13283a", width=2) for y in range(0, h, 32)]; d.polygon([(120, 220), (200, 90), (330, 90), (330, 160), (410, 160), (410, 220)], outline="#7fb7dc", width=5); d.text((18, 28), "PIÈCE 04 · TOLÉRANCE 0,02", font=P(24), fill="#7fb7dc", anchor="lm")
    boite((.4, .035, .28), (0, 0, .3), n, .01); decal(.36, .24, (0, -.0185, .3), image("ecran", 512, 340, ec, rayon=.003, rug=.18, usure=0, sale=.2), (90, 0, 0)); cyl(.013, .2, (0, .03, .12), a, seg=12); boite((.2, .15, .014), (0, .02, .007), n, .004); boite((.36, .13, .02), (0, -.17, .01), n, .005); [boite((.023, .021, .008), (-.155 + i * .0282, -.21 + j * .027, .023), g, .003, 1) for i in range(12) for j in range(4)]; deplace(depuis(n0), (.38, -.17, .89), (0, 0, -16))
    boite((.4, .26, .2), (-.36, 0, .315), g, .01); boite((.5, .3, .16), (.25, 0, .295), n, .01); cle((-.35, -.3, .896), (0, 0, 80), a); cle((-.3, -.22, .896), (0, 0, 72), a, .15); [cyl(.02, .06, (-.55 + i * .055, -.05, .92), a, seg=14) for i in range(3)]; tube([(-.62, .3, .89), (-.62, .33, 1.35), (-.5, .22, 1.5), (-.35, .1, 1.5)], .01, n); tour([(.02, 0), (.034, -.02), (.08, -.085), (.083, -.09)], p, 22, (-.33, .08, 1.51), (20, -10, 0), ferme=False)
@modele(tex=2048, tris=15000)
def bh_fourneau():
    """four de pierre et tôle : cuve maçonnée, gueule d'acier, cheminée ; feu visible par la grille"""
    pi_ = [M("pierre%d" % i, c, col2=d, rug=.9, ech=16, var=.7, usure=.3, sous=("a39c8f", 0, .9), rayon=.008, sale=.9, crasse="14100c", relief=.7, ech_relief=70, poussiere=.2) for i, (c, d) in enumerate((("7b7468", "565046"), ("8a7f6e", "635845"), ("6b675f", "4a4741")))]; m = M("mortier", "6f6a60", rug=.95, ech=60, relief=.9, ech_relief=160, rayon=.008, usure=0, sale=.8, crasse="1a1510"); a = acier("fonte", "3c3a38", .55, rayon=.005, rouille=.45, usure=.5, sous=("8a857c", 1, .4)); su = M("suie", "15120f", rug=.95, rayon=.01, sale=0); br = M("braise", "c9480f", col2="2a0c04", rug=.9, ech=40, var=.8, sale=0, usure=0, relief=.6)
    R0, H = .4, .78; tour([(0, 0), (R0 - .03, 0), (R0 - .035, .45), (R0 - .06, .68), (.2, .86), (.0, .87)], m, 28, lisse=60)
    rang = 7
    for i in range(rang):
        z = .055 + i * .108; R = R0 - (0 if z < .5 else (z - .5) * .32); n = max(9, round(2 * pi * R / .2)); da = 2 * pi / n
        for k in range(n):
            t = da * (k + .5 * (i % 2)) + random.uniform(-.03, .03); x, y = R * cos(t), R * sin(t)
            if y < -.2 and abs(x) < .2 and .1 < z < .5: continue
            o = roche(.5, random.randint(0, 9999), random.choice(pi_), sub=2, facettes=3, fin=.05, aplat=(1, 1, 1)); s = Matrix.Diagonal((da * R * .98 * random.uniform(.92, 1.05), .15, .112 * random.uniform(.92, 1.06), 1)); o.data.transform(Matrix.Translation((x * .94, y * .94, z)) @ Matrix.Rotation(t + pi / 2, 4, "Z") @ s @ Matrix.Diagonal((1.25, 1.25, 1.25, 1)))
    boite((.46, .1, .46), (0, -.36, .3), a, .012, 3); boite((.34, .1, .3), (0, -.375, .3), su, .004)
    [boite((.34, .02, .022), (0, -.424, .2 + i * .05), a, .006) for i in range(5)]; [roche(.035, i, br, (-.12 + .06 * (i % 5), -.405, .185 + .03 * (i // 5)), 2) for i in range(10)]
    boite((.4, .16, .025), (0, -.46, .13), a, .006); cyl(.17, .05, (0, 0, .87), a, seg=28, b=.012); cyl(.085, .62, (0, .02, 1.18), a, seg=24, b=.006); [cyl(.093, .025, (0, .02, z), a, seg=24, b=.005) for z in (.95, 1.2, 1.42)]; tour([(.13, 0), (.1, .03), (0, .09)], a, 24, (0, .02, 1.56)); [cyl(.006, .1, (.07 * cos(t), .02 + .07 * sin(t), 1.53), a, seg=6) for t in (.5, 2.6, 4.7)]
    tour([(.05, 0), (.08, .02), (.1, .06), (.095, .07), (.05, .035), (0, .03)], a, 20, (.0, -.24, .8), ferme=False) if 0 else None; [roche(.05, 40 + i, pi_[i % 3], (.3 * cos(i * 1.7) * 1.35, -.3 + .1 * sin(i * 3), .02), 3) for i in range(4)]
@modele(tex=2048, tris=18000)
def bh_lit():
    """lit de camp : cadre d'acier, matelas affaissé, couverture tirée, oreiller"""
    a = peint("cadre", "4f554a", rayon=.004, rouille=.4, usure=.7); ma = tissu("matelas", "b0a68e", 380., .6, col2="8d8064", rayon=.01, sale=.7, crasse="4c3d27"); co = tissu("couverture", "59402e", 230., 1., col2="402c1e", rayon=.012, sale=.5, usure=.5, sous=("83694f", 0, .95)); dr = tissu("drap", "b9b3a2", 500., .4, col2="98907b", rayon=.01, sale=.5)
    L, l, h = 1.95, .86, .3
    for s in (-1, 1):
        hh = .62 if s > 0 else .46; tube([(-l / 2, s * L / 2, 0), (-l / 2, s * L / 2, hh - .08), (-l / 2 + .08, s * L / 2, hh), (l / 2 - .08, s * L / 2, hh), (l / 2, s * L / 2, hh - .08), (l / 2, s * L / 2, 0)], .017, a, 12, 5); [cyl(.009, hh - h, (x, s * L / 2, (hh + h) / 2), a, seg=10) for x in (-.27, -.13, 0, .13, .27)]; cyl(.013, l, (0, s * L / 2, h), a, "x", 10); [boite((.04, .05, .06), (x * l / 2, s * (L / 2 - .015), h - .01), a, .005) for x in (-1, 1)]
    [boite((.035, L, .035), (x * (l / 2 - .02), 0, h - .01), a, .004) for x in (-1, 1)]; [boite((l - .04, .03, .006), (0, -.85 + i * .17, h), a, .002, 1) for i in range(11)]; N = lambda x, y, z, e, g=0: noise.fractal(Vector((x * e + g, y * e, z * e)), 1., 2., 4)
    def mat(u, v):
        t = 2 * pi * v; c, s_ = cos(t), sin(t); e = .22; cx = math.copysign(abs(c) ** e, c); cz = math.copysign(abs(s_) ** e, s_); y = (u - .5) * (L - .06); f = min(1, 14 * min(u, 1 - u) + .55); x = cx * (l / 2 - .025) * (.94 + .06 * f); z = h + .075 + cz * .07 * f - (.02 * math.exp(-((x / .3) ** 2)) if cz > 0 else 0) + N(x, y, z=cz, e=4) * .008; return (x, y, z)
    nappe(mat, 40, 40, ma); [nappe(lambda u, v, s=s: ((v - .5) * (l - .08), s * (L / 2 - .031), h + .012 + u * .126), 4, 12, ma) for s in (-1, 1)]
    def couv(u, v):
        x = (v - .5) * 1.34; y = -L / 2 + .06 + u * 1.28; b = l / 2 - .015; ex = abs(x) - b; bord = max(0, ex); z = h + .165 + N(x, y, 0, 3.2) * .018 + N(x, y, 0, 9, 5) * .007 + .012 * sin(u * 9 + x * 5) * (1 if u > .8 else .3)
        if ex > -.05: q = (ex + .05) / .28; z -= .27 * min(1, max(0, q)) ** 1.25; x = math.copysign(min(abs(x), b + .012 + .02 * abs(sin(y * 17 + (x > 0) * 2)) * min(1, bord * 7) + .02), x)
        return (x, y + .03 * sin(x * 7) * u, z)
    nappe(couv, 60, 60, co, .008); nappe(lambda u, v: ((v - .5) * (l + .0), .39 + .14 * u + .02 * sin(v * 9), h + .172 + .022 * sin(pi * u) + N(v * 2, u, 0, 5) * .009 - (.1 * max(0, abs(v - .5) - .44) / .06)), 10, 36, dr, .008)
    def orl(u, v): t = 2 * pi * v; x = (u - .5) * .58; f = max(.03, 1 - abs(2 * u - 1) ** 3.2) ** .5; return (x * (1 + .06 * abs(cos(t)) ** 6), .74 + .17 * math.copysign(abs(cos(t)) ** .75, cos(t)) * (f * .85 + .15), h + .2 + .062 * sin(t) * f + N(x, cos(t), sin(t), 4, 9) * .012 - .02 * math.exp(-(x / .12) ** 2) * max(0, sin(t)))
    nappe(orl, 30, 30, dr)
@modele(tex=2048, tris=12000)
def bh_armoire_outils():
    p = peint("tole", "56604f", col2="414a3c", rayon=.005, usure=.85, rouille=.4, poussiere=.3, sale=.8); a = acier("acier", "7a7873", .42, rayon=.003, rouille=.3); n = plastique("noir", "1b1c1e", rayon=.003); j = peint("jaune", "b28c1c", rayon=.004)
    boite((.9, .5, 1.78), (0, .02, .98), p, .008, bosse=.003, decoupe=.3); boite((.94, .54, .03), (0, .02, 1.875), p, .006); [boite((.06, .06, .1), (x, y, .05), n, .006) for x in (-.4, .4) for y in (-.18, .22)]
    for s in (-1, 1):
        boite((.43, .022, 1.7), (s * .2185, -.243, .985), p, .005, bosse=.0025, decoupe=.25); boite((.33, .01, .5), (s * .2185, -.255, 1.42), p, .008); boite((.33, .01, .62), (s * .2185, -.255, .72), p, .008); [boite((.24, .012, .009), (s * .2185, -.262, 1.6 - i * .03), n, .002, 1) for i in range(6)]; [cyl(.011, .1, (s * .443, -.25, z), a, seg=10) for z in (.35, 1.62)]
    boite((.05, .02, .2), (.045, -.262, 1.0), a, .005); tube([(.045, -.27, 1.05), (.045, -.31, 1.045), (.045, -.31, .955), (.045, -.27, .95)], .008, a, 10, 3); boite((.12, .022, .05), (0, -.268, 1.18), a, .005); boite((.055, .026, .05), (0, -.292, 1.135), j, .008); tube([(-.017, -.292, 1.155), (-.017, -.292, 1.19), (0, -.292, 1.205), (.017, -.292, 1.19), (.017, -.292, 1.155)], .005, a, 8, 3)
    def et(d, w, h, P): d.rectangle((0, 0, w, h), fill="#b28c1c"); d.rectangle((10, 10, w - 10, h - 10), outline="#1a1712", width=7); d.text((w / 2, h * .38), "ZONE", font=P(90), fill="#1a1712", anchor="mm"); d.text((w / 2, h * .72), "PROTÉGÉE", font=P(80), fill="#1a1712", anchor="mm")
    decal(.24, .13, (-.2185, -.2612, .82), image("etiq", 512, 280, et, rayon=.005, usure=.8, rayures=.8, sale=.6)); [boite((.012, .4, 1.5), (s * .4555, .02, 1.0), p, .004) for s in (-1, 1)]
@modele(tex=2048, tris=13000)
def bh_collecteur_eau():
    b = plastique("fut", "2d4f74", col2="22405f", rayon=.006, usure=.5, sous=("6d87a0", 0, .7), poussiere=.4, sale=.8); w = bois("bois", "77603f", "493521", .9, "Z", rayon=.005, usure=.5); wx = bois("boisx", "77603f", "493521", .9, "X", rayon=.005, usure=.5); t = tissu("bache", "4f6157", 260., .5, col2="3b4a42", rayon=.008, sale=.6, rug=.6); a = acier("acier", "7c7a75", .4, rayon=.003, rouille=.3); c = tissu("corde", "8f7c56", 700., 1.2, rayon=.003)
    pr = [(0, .0), (.235, 0), (.262, .02)]
    for z0, z1 in ((.04, .27), (.31, .54), (.58, .8)): pr += [(.262, z0 - .012), (.274, z0), (.274, z0 + .018), (.262, z0 + .03), (.266, (z0 + z1) / 2), (.262, z1)]
    pr += [(.274, .82), (.274, .84), (.258, .862), (.245, .862), (.245, .84), (0, .84)]; tour(pr, b, 40, (0, 0, .09)); [boite((.7, .1, .045), (0, y, .067), wx, .005) for y in (-.2, 0, .2)]; [boite((.08, .6, .045), (x, 0, .0225), w, .005) for x in (-.28, .28)]
    for x in (-.5, .5):
        for y in (-.5, .5): boite((.055, .055, 1.6 - (.12 if y < 0 else 0)), (x, y, .8 - (.06 if y < 0 else 0)), w, .005, rot=(2.5 * (1 if y > 0 else -1), -2.5 * (1 if x > 0 else -1), 0)); [cyl(.036, .05, (x, y, 1.5 - (.12 if y < 0 else 0)), c, seg=14)]
    def ba(u, v): x, y = (u - .5) * 1.1, (v - .5) * 1.1; r = math.hypot(x, y); q = max(0, 1 - r / .62); bord = max(abs(x), abs(y)) / .55; return (x, y, 1.53 + .06 * (y / .55) - .42 * q ** 1.6 + .03 * noise.noise(Vector((x * 4, y * 4, 0))) - .035 * sin(pi * u) * sin(pi * v) + .012 * sin(math.atan2(y, x) * 14) * q ** .5 * (1 - q))
    nappe(ba, 40, 40, t, .006); cyl(.03, .26, (0, 0, 1.0), b, seg=16); cyl(.02, .05, (0, -.285, .2), a, "y", 14); boite((.03, .05, .05), (0, -.32, .2), a, .006); cyl(.012, .05, (0, -.33, .165), a, seg=12); boite((.012, .06, .012), (0, -.32, .235), a, .003)
@modele(tex=1024, tris=9000)
def bh_piege():
    a = acier("acier", "5f5b55", .5, rayon=.003, rouille=.55, usure=.6, sale=.9); c = acier("chaine", "56524c", .5, rayon=.002, rouille=.6)
    for s in (-1, 1):
        n = 26; pts = [(.23 * cos(pi * i / n), 0, .23 * sin(pi * i / n)) for i in range(n + 1)]; k = len(PIECES); tube(pts, .0095, a, 8, 0, plat=.55)
        for i in range(2, n - 1, 2): t = pi * i / n; o = tour([(.009, 0), (.0085, .008), (0, .034)], a, 6, (0, 0, 0)); o.data.transform(Matrix.Translation((.231 * cos(t), s * .004, .231 * sin(t))) @ Matrix.Rotation(-(t - pi / 2), 4, "Y"))
        deplace(depuis(k), (0, s * .012, .028), (-s * 78, 0, 0))
    boite((.62, .035, .009), (0, 0, .008), a, .003); boite((.035, .3, .009), (0, 0, .013), a, .003); [boite((.035, .05, .05), (x, 0, .03), a, .005) for x in (-.24, .24)]
    for s in (-1, 1): tube([(s * .2, 0, .02), (s * .29, .012, .055), (s * .36, 0, .03), (s * .29, -.012, .012), (s * .21, 0, .035)], .012, a, 8, 5, plat=.35)
    cyl(.062, .005, (0, 0, .036), a, seg=26, b=.0015); cyl(.006, .03, (0, 0, .02), a, seg=8); boite((.1, .014, .005), (.06, .06, .04), a, .001, rot=(0, 0, 40))
    for i in range(7): t = [2 * pi * j / 12 for j in range(12)]; k = len(PIECES); tube([(.017 * cos(q), .0095 * sin(q), 0) for q in t], .0032, c, 7, 0, True); deplace(depuis(k), (-.33 - .024 * i, -.012 * i * (1 + .3 * i), .012), (0 if i % 2 else 80, 0, 20 + i * 7))
@modele(tex=2048, tris=15000)
def bh_recycleur():
    p = peint("tole", "586b46", col2="425236", rayon=.008, usure=.8, rouille=.35, poussiere=.35, sale=.8); g = peint("gris", "55585a", rayon=.007, rouille=.35, usure=.8); a = acier("acier", "777570", .42, rayon=.005, rouille=.35); n = plastique("noir", "1b1c1e", rayon=.004); j = peint("jaune", "b08a1c", rayon=.005, rouille=.2); r = plastique("rouge", "9b2218", rayon=.004)
    [boite((.12, 1.1, .12), (x, 0, .06), g, .01) for x in (-.6, .6)]; boite((1.4, 1.05, .7), (0, 0, .47), p, .014, bosse=.003, decoupe=.35); [boite((.07, 1.09, .74), (x, 0, .47), g, .008) for x in (-.7, 0, .7)]
    n0 = len(PIECES)                                                                       # trémie
    for k, (L, q) in enumerate(((1.16, .42), (1.0, .5), (1.16, .42), (1.0, .5))):
        d = .29 if k % 2 == 0 else .4; m = len(PIECES); plaque([(-L * .5, .3), (L * .5, .3), (L * .36, -.3), (-L * .36, -.3)], .02, g, rot=(90, 0, 0), b=.004); deplace(depuis(m), (0, 0, 0), (24, 0, 0)); deplace(depuis(m), (0, -(.42 if k % 2 == 0 else .52), 0)); deplace(depuis(m), (0, 0, 0), (0, 0, 90 * k))
    deplace(depuis(n0), (-.1, .02, 1.2)); [cyl(.09, .7, (-.1, y, .95), a, "x", 24, .01) for y in (-.12, .16)]; [cyl(.115, .03, (-.38 + i * .08, (-.12, .16)[i % 2], .95), a, "x", 12, .004) for i in range(8)]
    boite((.44, .36, .36), (.38, .27, 1.0), g, .02); [boite((.02, .3, .26), (.34 + i * .045, .08, 1.0), g, .004) for i in range(5)] if 0 else None; cyl(.15, .42, (.45, .26, 1.0), j, "x", 28, .02); [boite((.36, .012, .31), (.45, .26, 1.0), j, .003, rot=(t, 0, 0)) for t in (0, 30, 60, 90, 120, 150)]; cyl(.12, .06, (.7, .26, 1.0), n, "x", 24)
    def et(d, w, h, P): d.rectangle((0, 0, w, h), fill="#b08a1c"); d.polygon([(w * .16, h * .82), (w * .29, h * .2), (w * .42, h * .82)], outline="#17150f", width=14); d.text((w * .29, h * .62), "!", font=P(130), fill="#17150f", anchor="mm"); d.text((w * .7, h * .36), "BROYEUR", font=P(64), fill="#17150f", anchor="mm"); d.text((w * .7, h * .66), "MAINS HORS TRÉMIE", font=P(30), fill="#17150f", anchor="mm")
    decal(.4, .21, (-.35, -.528, .6), image("etiq", 640, 336, et, rayon=.006, usure=.8, rayures=.9, sale=.6)); boite((.5, .1, .24), (.36, -.55, .3), g, .008); boite((.44, .06, .18), (.36, -.585, .3), n, .004); boite((.5, .3, .03), (.36, -.66, .16), a, .005, rot=(18, 0, 0))
    boite((.26, .1, .34), (.38, -.56, .68), g, .01); [cyl(.024, .02, (.32 + .06 * i, -.617, .78), (r, MATS["tole"], n)[i], "y", 18) for i in range(3)]; boite((.16, .012, .08), (.38, -.612, .65), n, .003); tube([(.38, -.56, .5), (.38, -.6, .42), (.2, -.56, .4), (0, -.545, .42)], .012, n); tube([(-.72, .3, .9), (-.86, .3, .9), (-.9, .3, 1.0), (-.9, .3, 1.75)], .045, a, 16, 6); [rivet((x, -.528, z), .009, a, "-y") for x in (-.62, -.08) for z in (.2, .36, .52, .68, .78)]
@modele(tex=2048, tris=13000)
def bh_comptoir():
    w = bois("bois", "7a5f3f", "44301c", .8, "X", rayon=.006, usure=.7, poussiere=.2); wz = bois("boisz", "6d5336", "3e2c1b", .8, "Z", rayon=.006, usure=.6); t = tissu("toile", "7f4a32", 260., .5, col2="613523", rayon=.01, sale=.6); t2 = tissu("toile2", "b6a684", 260., .5, col2="958463", rayon=.01, sale=.6); a = acier("acier", "777570", .42, rayon=.003, rouille=.3); c = [plastique("boite%d" % i, k, rayon=.003) for i, k in enumerate(("8a3a2a", "3d5a63", "a08a3e", "5d6b45"))]
    for i in range(12): boite((.19, .028, .92), (-1.1 + i * .2, -.4, .48), wz, .005)
    [boite((.028, .19, .92), (s * 1.18, -.3 + i * .2, .48), wz, .005) for s in (-1, 1) for i in range(4)]; [boite((2.5, .19, .04), (0, -.42 + i * .195, .965), w, .006) for i in range(5)]; [boite((2.42, .03, .08), (0, -.42, z), w, .005) for z in (.12, .82)]
    for x in (-1.2, 1.2): boite((.08, .08, 2.35), (x, -.42, 1.175), wz, .007); boite((.08, .08, 2.6), (x, .46, 1.3), wz, .007); boite((.05, 1.0, .07), (x, .02, 2.36), wz, .005, rot=(15, 0, 0))
    boite((2.5, .06, .1), (0, -.44, 2.3), w, .006); boite((2.5, .05, .08), (0, .46, 2.55), w, .006); [boite((2.3, .24, .03), (0, .4, z), w, .005) for z in (1.35, 1.8)]
    for i in range(10): nappe(lambda u, v, i=i: (-1.3 + (i + v) * .26, .56 - 1.34 * u, 2.62 - .36 * u - .05 * sin(pi * u) - (0 if u < .86 else (u - .86) * 1.0) + .012 * sin(v * pi)), 14, 4, (t, t2)[i % 2], .008)
    for z in (1.365, 1.815):
        x = -1.05
        while x < 1.0: k = random.random(); h = random.uniform(.12, .26); (boite((.16, .14, h), (x, .4, z + h / 2), random.choice(c), .008, rot=(0, 0, random.uniform(-12, 12))) if k < .5 else cyl(random.uniform(.045, .07), h, (x, .4, z + h / 2), random.choice(c + [a]), seg=18, b=.005)); x += random.uniform(.19, .3)
    n0 = len(PIECES); boite((.3, .24, .06), (0, 0, .03), c[1], .01); cyl(.02, .12, (0, .04, .12), a, seg=14); tour([(0, 0), (.13, .004), (.16, .03), (.155, .03), (.125, .01), (0, .006)], a, 28, (0, .04, .18)); deplace(depuis(n0), (.75, -.1, .985), (0, 0, -10)); boite((.36, .26, .16), (-.7, -.05, 1.065), w, .006); [cyl(.032, .1, (-.82 + i * .08, -.05 + .07 * (i % 2), 1.16), a, seg=14) for i in range(4)]
    def et(d, w_, h, P): d.rectangle((0, 0, w_, h), fill="#33271a"); d.text((w_ / 2, h / 2), "TROC", font=P(180), fill="#d8c594", anchor="mm"); d.rectangle((14, 14, w_ - 14, h - 14), outline="#d8c594", width=6)
    boite((.86, .03, .3), (0, -.435, .52), w, .006); decal(.8, .25, (0, -.4515, .52), image("ens", 800, 250, et, rayon=.006, usure=.8, sale=.5))

# ---------------------------------------------------------------- matières brutes
def tas(fs):
    for i, f in enumerate(fs): f(i)
def pierre_mat(nom, col, col2, veines=None, **k):
    def f(s, co, c, r, me, h):
        if not veines: return c, r, me, h
        vcol, vmet, vrug, ech, q = veines; v = s.rampe(s.bruit(co, ech, 9, .72, 1.2), .62 - q, .68 - q); v2 = s.voronoi(co, ech * 5); return s.mix(v, c, s.mix(v2, _lin2(vcol), s.mul(s.sockc(_lin2(vcol)), .55))), s.mixf(v, r, vrug), s.mixf(v, me, vmet), s.math("ADD", h, s.math("MULTIPLY", v, s.math("ADD", .5, s.math("MULTIPLY", v2, .9))))
    return M(nom, col, col2=col2, motif=f, **{**dict(rug=.88, ech=22, var=.7, usure=.25, sous=("9b948a", 0, .9), rayon=.004, sale=.75, relief=.8, ech_relief=130), **k})
from forge import _lin as _lin2
@modele(tex=1024, tris=6000)
def bh_minerai(): p = pierre_mat("minerai", "5a4c43", "3a302b", ("9c5a33", .35, .5, 26, .03)); roche(.082, 4, p, (0, 0, .055)); roche(.034, 8, p, (.095, -.05, .02), 4); roche(.022, 9, p, (-.085, -.065, .014), 4)
@modele(tex=1024, tris=6000)
def bh_minerai_riche(): p = pierre_mat("minerai", "4b4541", "2e2a28", ("c3c0b8", 1., .3, 24, .09)); roche(.08, 14, p, (0, 0, .055)); roche(.036, 18, p, (-.09, -.045, .021), 4); roche(.024, 19, p, (.08, -.07, .015), 4)
@modele(tex=1024, tris=6000)
def bh_soufre_brut(): p = pierre_mat("soufre", "6e675a", "4a443a", ("c9ac25", 0, .65, 22, .1)); roche(.08, 24, p, (0, 0, .055)); roche(.032, 28, p, (.09, .045, .02), 4); roche(.026, 29, p, (.05, -.09, .016), 4)
@modele(tex=1024, tris=7000)
def bh_soufre(): p = pierre_mat("soufre", "c8ab27", "9a7d17", ("e0ce62", 0, .4, 40, .02), sous=("e9da85", 0, .5), usure=.5, crasse="54420f"); [roche(r, 30 + i, p, c, 4, 7, (1, 1, .85)) for i, (r, c) in enumerate(((.042, (0, 0, .03)), (.034, (.062, .016, .024)), (.03, (-.05, .035, .021)), (.028, (-.035, -.045, .02)), (.024, (.03, -.055, .017)), (.026, (.02, .012, .068)), (.014, (.085, -.045, .01)), (.012, (-.08, -.02, .009))))]
@modele(tex=1024, tris=7000)
def bh_charbon(): p = pierre_mat("charbon", "191817", "0b0b0b", ("34332f", 0, .22, 30, .05), usure=.35, sous=("3b3a38", 0, .3), rug=.55, crasse="060606"); [roche(r, 50 + i, p, c, 4, 5, (1, 1, .8), .03, (0, 0, i * 40)) for i, (r, c) in enumerate(((.044, (0, .01, .03)), (.037, (.066, -.006, .025)), (.034, (-.058, .02, .023)), (.03, (-.02, -.055, .02)), (.026, (.045, -.055, .017)), (.032, (.015, .0, .073)), (.013, (.09, -.055, .009)), (.011, (-.075, -.05, .008))))]
def os_long(L, r, mat, c, rot, courbe=.05):
    k = len(PIECES); n, sg = 44, 20
    def f(u, v):
        t = 2 * pi * v; e = min(u, 1 - u) * L; q = math.exp(-((e / (r * 1.7)) ** 2)); R = r * (.62 + .12 * abs(2 * u - 1) + q * .62); lobes = q * r * .55 * abs(cos(t)) ** 1.5 * (1 if u > .5 else .85) - q * r * .25 * abs(sin(t)) ** 6; bout = math.sqrt(max(0, 1 - max(0, 1 - e / (r * .75)) ** 2)); x = (R + lobes) * cos(t) * bout; y = (R * .82) * sin(t) * bout
        g = noise.fractal(Vector((x * 60, y * 60, u * L * 30)), 1., 2., 4) * r * .05; return (x + g + courbe * L * sin(pi * u) * .5, y + g, (u - .5) * L)
    nappe(f, n, sg, mat); return deplace(depuis(k), c, rot)
def mat_os(nom="os"):
    def f(s, co, c, r, me, h): p = s.bruit(co, 420., 4, .7); q = s.rampe(p, .56, .66); g = s.rampe(s.bruit(co, 28., 8, .7), .5, .72); return s.mix(s.math("MULTIPLY", g, .6), s.mix(s.math("MULTIPLY", q, .5), c, _lin2("5b4630")), _lin2("8a7048")), s.math("ADD", .55, s.math("MULTIPLY", g, .25)), 0., s.math("ADD", h, s.math("MULTIPLY", q, -.5))
    return M(nom, "c4b696", col2="a08c68", motif=f, rug=.6, ech=30, var=.5, usure=.2, sous=("dccfb0", 0, .5), rayon=.003, sale=.8, crasse="3a2a19", relief=.25)
@modele(tex=1024, tris=7500)
def bh_os():
    m = mat_os(); os_long(.235, .0125, m, (0, 0, .017), (90, 0, 62)); os_long(.21, .0115, m, (.01, .006, .036), (90, 8, -34)); os_long(.13, .008, m, (-.05, -.055, .011), (90, 0, 100)); tube([(.05, -.075, .006), (.075, -.05, .009), (.09, -.02, .01), (.09, .015, .009), (.078, .045, .006)], [.0035, .005, .0052, .0045, .003], m, 10, plat=.55)
def lien(c, L, r, mat, axe="y", tours=9):
    for i in range(tours): t = i / (tours - 1) - .5; o = tube([(1.06 * r * cos(2 * pi * j / 16), 1.06 * r * sin(2 * pi * j / 16), .0016 * cos(2 * pi * j / 16 + i)) for j in range(16)], L / tours * .62, mat, 7, 0, True); o.data.transform(Matrix.Translation(Vector(c) + (Vector((0, t * L, 0)) if axe == "y" else Vector((0, 0, t * L)))) @ (Matrix.Rotation(pi / 2, 4, "X") if axe == "y" else Matrix.Identity(4)))
@modele(tex=1024, tris=9000)
def bh_massue_os():
    m = mat_os(); cu = tissu("cuir", "4a2f1c", 900., .4, col2="2f1d11", rayon=.002, rug=.6, sale=.6); os_long(.62, .0225, m, (0, 0, 0), (90, 0, 0), .02); lien((0, .19, 0), .13, .0185, cu); lien((0, -.21, 0), .05, .021, cu, tours=5)
    for i in range(7): t = 2 * pi * i / 7; o = tour([(.0085, 0), (.007, .014), (.003, .034), (0, .046)], m, 9, lisse=70); o.data.transform(Matrix.Translation((.018 * cos(t), -.25 - .022 * (i % 2), .018 * sin(t))) @ Vector((cos(t), -.25, sin(t))).to_track_quat("Z", "Y").to_matrix().to_4x4())
@modele(tex=1024, tris=6500)
def bh_couteau_os():
    m = mat_os(); cu = tissu("cuir", "4a2f1c", 900., .4, col2="2f1d11", rayon=.0018, rug=.6, sale=.6); L = .175
    def lame(u, v): t = 2 * pi * v; l_ = .0165 * (1 - max(0, u - .35) ** 2 * 2.3) * (1 - .1 * u); e = .0042 * (1 - u * .75); x = l_ * math.copysign(abs(cos(t)) ** 1.1, cos(t)); y = e * math.copysign(abs(sin(t)) ** 1.3, sin(t)) * (1 - .8 * max(0, cos(t)) ** 2); g = noise.noise(Vector((x * 90, u * 22, 1))) * .0011; return (x + g + .012 * u * u, -.02 - u * L, y)
    nappe(lame, 34, 18, m); os_long(.13, .0125, m, (0, .045, 0), (90, 0, 0), .02); lien((0, .04, 0), .085, .0105, cu, tours=11); lien((0, -.017, 0), .014, .0145, cu, tours=4)

# ---------------------------------------------------------------- étoffes, peaux, papiers
def pliee(mat, L, l, plis, ep, graine, dec=.0):
    """étoffe pliée en accordéon : profil à plat retourné sur lui-même, extrudé, puis froissé"""
    pts = []; H = ep * 2.6
    for i in range(plis):
        z = i * H + ep; a, b = (-L / 2, L / 2) if i % 2 == 0 else (L / 2, -L / 2); j = random.Random(graine + i).uniform(-.012, .012); a += j * (i > 0); b += j
        pts += [(a + (b - a) * k / 8, z) for k in range(9)]
        if i < plis - 1: s = 1 if b > 0 else -1; pts += [(b + s * H * .62 * sin(pi * k / 6), z + H / 2 - H / 2 * cos(pi * k / 6)) for k in range(1, 6)]
    n = len(pts) - 1
    def f(u, v):
        i = u * n; k = min(int(i), n - 1); q = i - k; x = pts[k][0] * (1 - q) + pts[k + 1][0] * q; z = pts[k][1] * (1 - q) + pts[k + 1][1] * q; y = (v - .5) * l * (1 + .03 * sin(z * 200)); w = noise.fractal(Vector((x * 11, y * 11, graine + z * 14)), 1., 2., 4); return (x + w * .004, y + w * .005 + .006 * sin(z * 90 + graine), max(ep * .5, z + w * ep * 1.1 + ep * .8 * noise.noise(Vector((x * 26, y * 26, 3 + graine))) - .010 * (abs(y) / (l / 2)) ** 4 * (z / (plis * H)) ))
    return nappe(f, n, 26, mat, ep)
@modele(tex=1024, tris=9000)
def bh_tissu():
    pliee(tissu("lin", "9c8f78", 620., .8, col2="7c6e58", rayon=.003, sale=.5), .24, .2, 6, .0036, 3); k = len(PIECES); pliee(tissu("rouge", "6e2f27", 620., .8, col2="51211b", rayon=.003, sale=.5), .2, .17, 3, .0036, 11); deplace(depuis(k), (.01, .004, .059), (0, 0, 13))
@modele(tex=1024, tris=9000)
def bh_bache():
    b = tissu("bache", "2f5570", 520., .5, col2="24435a", rayon=.003, sale=.5, rug=.5, usure=.5, sous=("7d93a0", 0, .7)); a = acier("oeillet", "a89a72", .35, rayon=.001); pliee(b, .3, .24, 6, .0032, 21); [tour([(.005, 0), (.0095, 0), (.0095, .0018), (.005, .0025), (.005, 0)], a, 18, (x, y, .053), ferme=False) for x, y in ((.12, .095), (.12, -.095))]; tube([(.0, -.125, .02), (.0, -.13, .045), (.0, -.08, .061), (.004, .0, .062), (0, .08, .061), (0, .13, .045), (0, .125, .02)], .0042, tissu("corde", "a08c62", 1500., 1.4, rayon=.0015))
@modele(tex=1024, tris=7000)
def bh_peau():
    cu = M("cuir", "8a6442", col2="5f4128", rug=.78, ech=14, var=.7, usure=.6, sous=("c0a07a", 0, .85), rayon=.004, sale=.5, relief=.5, ech_relief=380)
    def f(u, v):
        t = 2 * pi * v; R = .17 * (1 + .16 * cos(2 * t) + .26 * max(0, cos(2 * t + pi)) ** 5 * 0 + .24 * sum(math.exp(-((((t - a + pi) % (2 * pi)) - pi) / .2) ** 2) for a in (.75, 2.35, 3.9, 5.5)) + .05 * noise.noise(Vector((cos(t) * 3, sin(t) * 3, 2)))); r = u * R; x, y = r * cos(t) * 1.12, r * sin(t); return (x, y, .006 + .014 * noise.fractal(Vector((x * 9, y * 9, 1)), 1., 2., 4) * u + .022 * u ** 4 * (1 + sin(3 * t + 1)) * .6 + .012 * math.exp(-(x / .05) ** 2) * (1 - u))
    nappe(f, 26, 72, cu, .0028)
@modele(tex=1024, tris=6000)
def bh_metal():
    p = peint("tole", "6b7a6c", col2="58665a", rayon=.002, usure=.8, rouille=.7); a = acier("acier", "7b7873", .42, rayon=.0018, rouille=.5, usure=.7)
    def f(u, v, g): x, y = (u - .5) * .19, (v - .5) * .12; return (x + .008 * noise.noise(Vector((y * 30, g, 0))), y + .01 * noise.noise(Vector((x * 30, g, 5))), .02 * noise.fractal(Vector((x * 9, y * 9, g)), 1., 2., 3) + .03 * u * u * (g % 2) + .02 * max(0, v - .7) * 4)
    for i, m in enumerate((a, p, a)): k = len(PIECES); nappe(lambda u, v, i=i: f(u, v, i * 3.3 + 1), 14, 10, m, .0022); deplace(depuis(k), (.012 * i - .01, .01 * (i - 1), .012 + .016 * i), (4 * i, -5 * i, 37 * i))
    boite((.17, .02, .02), (0, -.075, .012), a, .001, rot=(0, 0, 8)); boite((.17, .003, .018), (0, -.064, .02), a, .0006, rot=(0, 0, 8)); cyl(.009, .15, (.03, .08, .011), a, (0, 90, -14), 16)
@modele(tex=1024, tris=6000)
def bh_poudre():
    b = acier("fer", "82807a", .4, rayon=.002, rouille=.35, usure=.5); po = M("poudre", "1c1b1a", col2="34322e", rug=.95, ech=600, var=.9, relief=1.4, ech_relief=900, sale=0, rayon=.002)
    def et(d, w, h, P): d.rectangle((0, 0, w, h), fill="#b9a06a"); d.rectangle((0, h * .12, w, h * .2), fill="#6d1f16"); d.rectangle((0, h * .8, w, h * .88), fill="#6d1f16"); [d.text((w * q, h * .5), "POUDRE NOIRE", font=P(50), fill="#2a1a10", anchor="mm") for q in (.25, .75)]
    e = image("etiq", 1024, 200, et, rayon=.002, usure=.7, sale=.6, rouille=.1); bm = nappe(lambda u, v: (.0465 * cos(2 * pi * u), .0465 * sin(2 * pi * u), .02 + v * .07), 40, 1, e); u = bm.data.uv_layers.new(name="img")
    for p in bm.data.polygons:
        for l in p.loop_indices: c = bm.data.vertices[bm.data.loops[l].vertex_index].co; q = (math.atan2(c.y, c.x) / (2 * pi) + .75) % 1; u.data[l].uv = (q if not (q < .01 and p.center.y * 0 + (math.atan2(p.center.y, p.center.x) / (2 * pi) + .75) % 1 > .5) else 1, (c.z - .02) / .07)
    tour([(0, 0), (.046, 0), (.048, .002), (.048, .005), (.0458, .008), (.0458, .1), (.048, .103), (.048, .106), (.044, .108), (.044, .098), (0, .098)], b, 40); tour([(.044, .0975), (.03, .1015), (.015, .104), (0, .105)], po, 30, lisse=80)
    k = len(PIECES); tour([(0, 0), (.047, 0), (.05, .002), (.05, .014), (.048, .016), (0, .016)], b, 36); deplace(depuis(k), (.078, -.03, .034), (68, 0, 30)); nappe(lambda u, v: ((.045 * u) * cos(2 * pi * v) * (1 + .2 * sin(3 * 2 * pi * v)) + .02, -.075 + .035 * u * sin(2 * pi * v), .013 * (1 - u) ** 1.2 + .0005), 10, 30, po)
@modele(tex=1024, tris=6000)
def bh_graisse():
    b = acier("fer", "7f7d77", .4, rayon=.002, rouille=.4); g = M("graisse", "c7b98f", col2="a8966a", rug=.32, ech=26, var=.6, relief=.35, ech_relief=60, sale=.35, crasse="6d5733", usure=0, rayon=.004); p = [(0, 0), (.062, 0), (.066, .003), (.069, .05), (.072, .052), (.071, .055), (.066, .053), (.064, .02), (0, .02)]; tour(p, b, 40)
    def f(u, v): t = 2 * pi * v; r = .0655 * u; x, y = r * cos(t), r * sin(t); return (x, y, .046 + .012 * noise.fractal(Vector((x * 26, y * 26, 4)), 1., 2., 4) + .006 * sin(t * 2 + u * 9) * u * (1 - u) * 3 - .02 * math.exp(-((x - .02) ** 2 + (y + .012) ** 2) / .0004))
    nappe(f, 18, 50, g); w = bois("bois", "80613e", "4b3520", 3., "X", rayon=.002); tube([(-.02, .0, .05), (.02, -.012, .062), (.07, -.02, .076), (.11, -.028, .088)], [.009, .005, .005, .0065], w, 10, plat=.6)
@modele(tex=1024, tris=5000)
def bh_plan():
    def pl(d, w, h, P):
        d.rectangle((0, 0, w, h), fill="#27496a"); [d.line([(x, 0), (x, h)], fill="#335a80", width=2) for x in range(0, w, 40)]; [d.line([(0, y), (w, y)], fill="#335a80", width=2) for y in range(0, h, 40)]; b = "#c3d3df"
        d.rectangle((110, 130, 470, 470), outline=b, width=7); d.line([(290, 130), (290, 330)], fill=b, width=7); d.line([(290, 330), (470, 330)], fill=b, width=7); d.arc((110, 390, 190, 470), 180, 270, fill=b, width=4); d.polygon([(600, 250), (760, 130), (920, 250)], outline=b, width=7); d.rectangle((625, 250, 895, 470), outline=b, width=7); d.rectangle((730, 350, 800, 470), outline=b, width=6); [d.line([(110, 510), (470, 510)], fill=b, width=3)]; d.text((290, 540), "4,00 m", font=P(34), fill=b, anchor="mm"); d.rectangle((640, 540, 990, 640), outline=b, width=4); d.text((815, 590), "ABRI TYPE B", font=P(40), fill=b, anchor="mm")
    p = image("plan", 1040, 680, pl, rayon=.0015, sale=.5, usure=.6, sous=("8fa6b8", 0, .9), rug=.85); ve = M("papier", "a8a797", rug=.9, rayon=.0015, sale=.5)
    def f(u, v):
        x = (u - .5) * .3; r = .011
        if x > .1: t = (x - .1) / r; k = r * (1 - .035 * t); return (.1 + k * sin(t), (v - .5) * .2, r - k * cos(t) + .0015 + .0007 * t)
        return (x, (v - .5) * .2, .0015 + .004 * max(0, -x - .08) / .07 * (1 + sin(v * 7)) + .0025 * noise.noise(Vector((x * 14, v * 4, 2))))
    o = nappe(f, 60, 12, p, 0); uv = o.data.uv_layers.new(name="img"); n = 13
    for q in o.data.polygons:
        for l in q.loop_indices: i = o.data.loops[l].vertex_index; uv.data[l].uv = (i // n / 60, (i % n) / 12)
    o2 = nappe(lambda u, v: tuple(Vector(f(u, v)) - Vector((0, 0, .0011))), 60, 12, ve, 0); bm = bmesh.new(); bm.from_mesh(o2.data); bmesh.ops.reverse_faces(bm, faces=bm.faces); bm.to_mesh(o2.data); bm.free()
    if o.data.polygons[0].normal.z < 0: o.data.flip_normals()
    if o2.data.polygons[0].normal.z > 0: o2.data.flip_normals()
@modele(tex=1024, tris=6000)
def bh_bons():
    def bi(d, w, h, P): d.rectangle((0, 0, w, h), fill="#b9b08a"); d.rectangle((14, 14, w - 14, h - 14), outline="#4d5a3c", width=6); d.rectangle((26, 26, w - 26, h - 26), outline="#7d8a62", width=2); d.ellipse((w / 2 - 90, h / 2 - 84, w / 2 + 90, h / 2 + 84), outline="#4d5a3c", width=6); d.text((w / 2, h / 2), "50", font=P(100), fill="#3c4830", anchor="mm"); d.text((w * .18, h * .3), "BON", font=P(48), fill="#4d5a3c", anchor="mm"); d.text((w * .82, h * .72), "ÎLE", font=P(48), fill="#4d5a3c", anchor="mm")
    b = image("bon", 640, 290, bi, rayon=.0012, sale=.5, usure=.5, sous=("d5cda9", 0, .9)); t = M("tranche", "a79f7d", col2="7f7757", rug=.95, rayon=.0012, ech=900, var=.8, sale=.6); k = M("bande", "6a2a1e", rug=.8, rayon=.0012, sale=.4)
    for (x, y, r, n, h0) in ((0, 0, 8, 9, 0), (.03, .012, -14, 7, .0125), (-.085, -.05, 38, 5, 0)):
        k0 = len(PIECES)
        for i in range(n): j = random.uniform(-.0015, .0015); boite((.15, .067, .00125), (j, random.uniform(-.001, .001), .0007 + i * .00135), t, .0003, 1, (0, 0, random.uniform(-1, 1)))
        z = n * .00135 + .0004; decal(.149, .0665, (0, 0, z + .0002), b, (0, 0, 0)); boite((.022, .0695, z + .0014), (.0, 0, (z + .0012) / 2), k, .0005, 1); deplace(depuis(k0), (x, y, h0), (0, 0, r))
@modele(tex=1024, tris=9000)
def bh_kit_couture():
    a = acier("acier", "9c9a94", .28, rayon=.0008, usure=.4, rouille=.1); f = tissu("fil", "7a2620", 2600., 1.6, rayon=.0012, sale=.25); f2 = tissu("fil2", "2e3a44", 2600., 1.6, rayon=.0012, sale=.25); w = bois("bobine", "94754c", "5f4527", 4., "Z", rayon=.001); cu = M("cuir", "50351f", col2="352213", rug=.7, rayon=.002, usure=.6, sous=("8d6a45", 0, .8), relief=.4, ech_relief=500); n = plastique("noir", "202123", rayon=.0012)
    nappe(lambda u, v: ((u - .5) * .19, (v - .5) * .13, .002 + .003 * noise.noise(Vector((u * 3, v * 3, 1)))), 14, 10, cu, .0025)
    for (x, y, m) in ((-.055, .03, f), (-.02, .036, f2)):
        tour([(0, 0), (.013, 0), (.013, .003), (.008, .006), (.008, .028), (.013, .031), (.013, .034), (0, .034)], w, 24, (x, y, .005)); [tube([(.0092 * (1 + .12 * sin(i * 1.7)) * cos(t), .0092 * (1 + .12 * sin(i * 1.7)) * sin(t), 0) for t in [2 * pi * j / 16 for j in range(16)]], .0013, m, 6, 0, True) for i in range(1)]; helice(.0095, .0021, 10, .00125, m, (x, y, .0115), 6, 18)
    tube([(-.045, .03, .018), (-.03, .0, .008), (-.05, -.03, .0055), (-.02, -.045, .0055), (.0, -.03, .0055)], .0007, f, 5); cyl(.0008, .055, (.0, -.045, .0062), a, (0, 90, 15), 8, .0003, .0004)
    for s in (-1, 1): k = len(PIECES); plaque([(-.004, -.005), (.005, -.005), (.0035, .055), (.0005, .062)], .0016, a, b=.0004); tube([(.0, -.004, 0), (-.004 * s, -.02, 0), (-.012 * s, -.034, 0), (-.007 * s, -.05, 0), (.004 * s, -.047, 0), (.005 * s, -.03, 0), (.001 * s, -.018, 0)], .0024, n, 8); deplace(depuis(k), (.045, .0, .0072 + .0009 * s), (0, 0, -62 + 13 * s))
    cyl(.0018, .004, (.045, 0, .0078), a, seg=10); [cyl(.0055, .002, (-.075 + i * .014, -.045 + .004 * (i % 2), .0065), (n, w)[i % 2], seg=16, b=.0005) for i in range(3)]
@modele(tex=1024, tris=9000)
def bh_corde():
    def f(s, co, c, r, me, h): return c, .95, 0., s.math("MULTIPLY", s.bruit(co, 900., 3, .7), .5)
    c = M("chanvre", "a48a5c", col2="7a6440", motif=f, rug=.95, ech=90, var=.7, sale=.8, crasse="33261a", rayon=.0022, usure=.3, sous=("c9b286", 0, .95)); pts = []
    for i in range(6 * 22 + 1): t = 2 * pi * i / 22; k = i / 22; R = .066 + .009 * (int(k) % 2) + .003 * sin(t * 3 + k); pts.append(Vector((R * cos(t) * 1.12, R * sin(t), .009 + .0098 * k + .002 * sin(t * 2 + k * 2))))
    e = pts[-1]; pts += [e + Vector((.012, .02, -.012)), e + Vector((.03, .034, -.035)), e + Vector((.055, .03, -.051)), e + Vector((.08, .012, -.0535))]
    def toron(P, rr, r, ph, pas):
        out = []; ref = Vector((0, 0, 1)); s = 0
        for i, p in enumerate(P):
            t = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized(); ref = (ref - t * ref.dot(t)).normalized(); q = t.cross(ref); s += (p - P[i - 1]).length if i else 0; a = ph + s * pas; out.append(p + ref * (rr * cos(a)) + q * (rr * sin(a)))
        return out
    fin = []
    for a, b in zip(pts, pts[1:]): fin += [a.lerp(b, k / 3) for k in range(3)]
    [tube(toron(fin, .0031, 0, 2 * pi * k / 3, 240.), .0034, c, 6, 0) for k in range(3)]; [tube([(.08 * cos(t) * .0 + x, y0 + .0, 0) for x, y0 in ((0, 0),)] * 2, .001, c) for t in ()]
    for y in (-.066, .066): k = len(PIECES); [tube([(.0145 * cos(2 * pi * j / 14), 0, .034 * sin(2 * pi * j / 14)) for j in range(14)], .0032, c, 7, 0, True) for _ in (0,)]; deplace(depuis(k), (.0, y * 1.08, .036), (0, 0, 90)); 
@modele(tex=1024, tris=9000)
def bh_bouteille_air():
    j = peint("jaune", "b98f1a", rayon=.003, usure=.6, rouille=.1); a = acier("laiton", "9d8a5a", .32, rayon=.0015); n = plastique("noir", "1b1c1e", rayon=.002); s = tissu("sangle", "23262b", 900., .6, rayon=.002)
    tour([(0, 0), (.05, .002), (.072, .012), (.078, .03), (.078, .4), (.07, .435), (.045, .465), (.022, .478), (.02, .5), (0, .5)], j, 40, lisse=50); tour([(0, -.006), (.076, -.006), (.082, .002), (.082, .055), (.079, .058)], n, 36, ferme=False); cyl(.018, .035, (0, 0, .515), a, seg=20); boite((.05, .032, .028), (0, 0, .535), a, .005); cyl(.017, .03, (.043, 0, .535), n, "x", 16, .004); cyl(.011, .04, (0, -.03, .535), a, "y", 14); [cyl(.0805, .035, (0, 0, z), s, seg=40, b=.002) for z in (.14, .34)]; [boite((.05, .02, .042), (0, -.082, z), n, .004) for z in (.14, .34)]
    tour([(0, 0), (.026, 0), (.026, .012), (.022, .015), (0, .015)], a, 24, (0, -.05, .535), (90, 0, 0)); tube([(0, -.05, .55), (.03, -.07, .58), (.1, -.05, .56), (.13, 0, .45), (.12, -.03, .3)], .007, n); tour([(0, 0), (.03, .003), (.035, .02), (.028, .035), (0, .04)], n, 24, (.12, -.03, .28), (100, 0, 20))
@modele(tex=1024, tris=9000)
def bh_lanterne():
    a = peint("tole", "7b3b22", col2="5c2a18", rayon=.0025, usure=.8, rouille=.45); f = acier("fil", "716e68", .45, rayon=.0015, rouille=.4); v = M("verre", "c9b98f", col2="a8925c", rug=.12, rayon=.002, usure=0, sale=.5, crasse="4a3c22", ech=20); 
    tour([(0, 0), (.062, 0), (.068, .004), (.07, .012), (.068, .038), (.06, .046), (.034, .052), (.03, .062), (.036, .068), (.036, .074), (0, .074)], a, 40); cyl(.01, .012, (.045, -.02, .05), f, seg=14); tour([(.03, .072), (.04, .088), (.046, .11), (.044, .134), (.034, .154), (.03, .16)], v, 34, ferme=False, lisse=80); tour([(.03, .156), (.042, .16), (.044, .168), (.032, .176), (.03, .196), (.036, .2), (.038, .206), (.02, .214), (0, .216)], a, 34)
    for s in (-1, 1): tube([(s * .058, 0, .04), (s * .072, 0, .07), (s * .072, 0, .16), (s * .055, 0, .19), (s * .034, 0, .19)], .0055, a, 12); cyl(.006, .012, (s * .075, 0, .15), f, "x", 10)
    [tube([(.05 * cos(t + q), .05 * sin(t + q), .1 + .012 * k) for t in [2 * pi * i / 20 for i in range(20)]], .0013, f, 6, 0, True) for k, q in ((0, 0), (2, 0))]; tube([(-.078, 0, .15), (-.085, 0, .2), (-.05, 0, .275), (0, 0, .295), (.05, 0, .275), (.085, 0, .2), (.078, 0, .15)], .0022, f, 8); cyl(.006, .05, (0, 0, .29), a, "x", 12); boite((.004, .05, .012), (.0, -.05, .078), f, .001) if 0 else None
@modele(tex=1024, tris=7000)
def bh_conserve():
    """boîte de ragoût ouverte, couvercle relevé, cuillère plantée"""
    f = acier("fer", "98968f", .3, rayon=.0014, rouille=.15, usure=.3); c = acier("inox", "a5a39c", .24, rayon=.001, usure=.2, sale=.4)
    def et(d, w, h, P):
        d.rectangle((0, 0, w, h), fill="#7d2a1b"); d.rectangle((0, h * .1, w, h * .16), fill="#d8bf7a"); d.rectangle((0, h * .84, w, h * .9), fill="#d8bf7a")
        for q in (.25, .75): d.ellipse((w * q - 170, h * .2, w * q + 170, h * .8), fill="#d8c48c"); d.text((w * q, h * .42), "RAGOÛT", font=P(74), fill="#4d1a10", anchor="mm"); d.text((w * q, h * .62), "boeuf et haricots", font=P(32), fill="#4d1a10", anchor="mm")
        [d.line([(w * .47 + i * 9, h * .3), (w * .47 + i * 9, h * .7)], fill="#efe6cb", width=3 + i % 3) for i in range(8)]
    e = image("etiq", 1024, 330, et, rayon=.0018, usure=.8, sale=.5, rug=.6); n_ = 48; bm = nappe(lambda u, v: (.0372 * cos(2 * pi * u), .0372 * sin(2 * pi * u), .008 + v * .083), n_, 1, e); u = bm.data.uv_layers.new(name="img")
    for p in bm.data.polygons:
        m = (math.atan2(p.center.y, p.center.x) / (2 * pi) + .5) % 1
        for l in p.loop_indices: v = bm.data.vertices[bm.data.loops[l].vertex_index].co; q = (math.atan2(v.y, v.x) / (2 * pi) + .5) % 1; q += 1 if q < m - .5 else -1 if q > m + .5 else 0; u.data[l].uv = (q, (v.z - .008) / .083)
    tour([(0, .0015), (.034, .0015), (.0352, 0), (.0383, 0), (.0388, .002), (.0378, .004), (.0366, .006), (.0366, .094), (.0378, .096), (.0388, .0985), (.0378, .1005), (.0362, .1), (.0355, .097), (.0355, .078), (0, .078)], f, 48)
    ra = M("ragout", "5a2a12", col2="381607", rug=.22, ech=70, var=.8, relief=.6, ech_relief=140, sale=0, usure=0, rayon=.003); nappe(lambda a, b: (.0352 * a * cos(2 * pi * b), .0352 * a * sin(2 * pi * b), .081 + .0035 * noise.fractal(Vector((a * cos(2 * pi * b) * 5, a * sin(2 * pi * b) * 5, 1)), 1., 2., 4)), 12, 40, ra); hr = M("haricot", "8c4a28", rug=.3, sale=.2, usure=0, rayon=.002)
    for i in range(9): t = i * 2.4; r = .007 + .0026 * i; k = len(PIECES); nappe(lambda a, b: ((a - .5) * .013, .0036 * sin(pi * a) ** .5 * cos(2 * pi * b) + .003 * (2 * a - 1) ** 2, .0032 * sin(pi * a) ** .5 * sin(2 * pi * b)), 8, 8, hr); deplace(depuis(k), (r * cos(t), r * sin(t), .0835), (0, 0, i * 77))
    k = len(PIECES); tour([(0, -.0004), (.03, -.0004), (.031, .0008), (.033, .0006), (.034, .0012), (.0335, .002), (.03, .0012), (.024, .0004), (.022, .0012), (0, .0012)], f, 40); deplace(depuis(k), (0, .0345, 0)); deplace(depuis(k), (0, .037, .0985), (68, 0, 0)); boite((.016, .0012, .02), (0, .0383, .0995), f, .0004, rot=(-12, 0, 0))
    nappe(lambda a, b: (.014 * (b * 2 - 1) * math.sin(pi * min(1, .06 + a)) ** .5, .0, 0) if 0 else ((b * 2 - 1) * (.0032 + .0022 * a ** 3 + (0)), -.004 - .03 * a, .083 + .098 * a + .004 * sin(pi * a)), 14, 6, c, .0016)
@modele(tex=1024, tris=5000)
def bh_seringue():
    """auto-injecteur de secours : corps gris-vert, embout orange, capuchon, notice collée ; aiguille vers +Y"""
    g = plastique("corps", "6d7567", rayon=.0012, usure=.4, sous=("a9ada2", 0, .6)); o = plastique("embout", "c25a16", rayon=.001, usure=.3, sous=("dc9a6a", 0, .6)); n = plastique("noir", "202224", rayon=.001); a = acier("aiguille", "b9b7b0", .2, rayon=.0004, usure=0, sale=.1); k = len(PIECES)
    tour([(0, -.066), (.0085, -.066), (.0105, -.064), (.0112, -.06), (.0112, .036), (.0105, .04), (.0085, .044), (.0085, .05), (0, .05)], g, 32); [cyl(.0116, .0022, (0, 0, z), g, seg=32, b=.0007) for z in (-.056, -.0515, -.047, .03, .0345)]; tour([(.0089, .044), (.0092, .046), (.0082, .058), (.006, .062), (.0022, .063), (0, .063)], o, 28); cyl(.0004, .016, (0, 0, .07), a, seg=8, b=0, r2=.0002); tour([(0, -.074), (.006, -.074), (.0072, -.072), (.0072, -.064)], o, 24)
    def et(d, w, h, P): d.rectangle((0, 0, w, h), fill="#d3cdb8"); d.rectangle((0, 0, 60, h), fill="#a32a1c"); d.rectangle((14, h / 2 - 8, 46, h / 2 + 8), fill="#efe9d6"); d.rectangle((22, h / 2 - 16, 38, h / 2 + 16), fill="#efe9d6"); d.text((82, h * .3), "SOIN D'URGENCE", font=P(40), fill="#22221e", anchor="lm"); d.text((82, h * .66), "PLANTER DANS LE BRAS · 5 s", font=P(26), fill="#a32a1c", anchor="lm")
    e = image("notice", 512, 160, et, rayon=.001, rug=.6); nu = 14; bm = nappe(lambda u, v: (.0115 * cos(-pi / 2 + (v - .5) * 1.9), .0115 * sin(-pi / 2 + (v - .5) * 1.9), -.04 + u * .064), 1, nu, e); uv = bm.data.uv_layers.new(name="img")
    for l in bm.data.loops: v = bm.data.vertices[l.vertex_index].co; t = (math.atan2(v.y, v.x) + pi / 2) / 1.9 + .5; uv.data[l.index].uv = ((v.z + .04) / .064, 1 - t)
    boite((.004, .003, .05), (.0125, 0, -.03), n, .001); deplace(depuis(k), (0, 0, 0), (-90, 0, 0))

# ---------------------------------------------------------------- porte, protections, vivres
@modele(tex=2048, tris=9000)
def bh_porte_metal():
    """porte de tôle soudée : cadre en cornière, renforts, judas à volet, verrous ; visible des deux côtés"""
    p = peint("tole", "5a5f58", col2="454a44", rayon=.005, usure=.85, rouille=.55, poussiere=.1, sale=.8); g = peint("cadre", "3e4143", rayon=.004, usure=.7, rouille=.5); a = acier("acier", "7a7771", .42, rayon=.003, rouille=.4); n = plastique("noir", "17181a", rayon=.003); r = peint("rappiece", "6d4a33", col2="4e3425", rayon=.004, usure=.7, rouille=.8)
    boite((1.04, .034, 2.12), (0, 0, 1.09), p, .003, bosse=.004, decoupe=.35)
    for s in (-1, 1):
        [boite((.06, .016, 2.18), (x, s * .024, 1.09), g, .004) for x in (-.51, .51)]; [boite((1.08, .016, .06), (0, s * .024, z), g, .004) for z in (.03, .78, 1.42, 2.15)]
        [rivet((x, s * .032, z), .0085, a, "y" if s > 0 else "-y") for x in (-.51, .51) for z in np.linspace(.12, 2.06, 9)]; [rivet((x, s * .032, z), .0085, a, "y" if s > 0 else "-y") for z in (.78, 1.42) for x in np.linspace(-.38, .38, 5)]
        boite((.36, .008, .3), (-.2, s * .0215, .42), r, .003, rot=(0, 5 * s, 0)); [rivet((-.2 + x, s * .026, .42 + z), .008, a, "y" if s > 0 else "-y") for x in (-.15, .15) for z in (-.12, .12)]
        boite((.34, .02, .13), (0, s * .024, 1.7), g, .005); boite((.27, .024, .06), (0, s * .026, 1.7), n, .003); boite((.12, .012, .1), (.17, s * .036, 1.7), a, .004)
        boite((.07, .012, .24), (.41, s * .03, 1.06), a, .005); tube([(.41, s * .034, 1.13), (.41, s * .075, 1.125), (.41, s * .078, 1.06), (.41, s * .075, .995), (.41, s * .034, .99)], .009, a, 10, 3); cyl(.011, .014, (.41, s * .034, .965), n, "y", 14)
        plaque([(-.028, .15), (.028, .15), (.42, .0), (.42, -.05)], .008, g, (-.42, s * .021, 1.1), (90, 0, 0), .002) if 0 else None
    [boite((.1, .05, .05), (.36, -.044, z), a, .006) for z in (.3, 1.88)]; [cyl(.013, .22, (.42, -.05, z), a, "x", 14) for z in (.3, 1.88)]; [cyl(.018, .13, (-.535, 0, z), a, seg=16, b=.004) for z in (.25, 1.09, 1.95)]
def tole_bombee(mat, pts, R, y0, trous=0, ep=.0025, dent=.004, g=0):
    """tôle découpée posée sur le corps : contour (x,z), bombée autour d'un rayon R"""
    n = 26; xs = [q[0] for q in pts]
    def bord(z, s):
        r = [a[0] + (b[0] - a[0]) * (z - a[1]) / (b[1] - a[1]) for a, b in zip(pts, pts[1:] + pts[:1]) if (a[1] - z) * (b[1] - z) <= 0 and a[1] != b[1]]; return (min(r) if s < 0 else max(r)) if r else 0
    z0, z1 = min(q[1] for q in pts), max(q[1] for q in pts)
    def f(u, v): z = z0 + (z1 - z0) * min(.999, max(.001, v)); x = bord(z, -1) * (1 - u) + bord(z, 1) * u; return (R * sin(x / R), y0 - R * cos(x / R) + R + dent * noise.fractal(Vector((x * 14, z * 14, g)), 1., 2., 3), z)
    return nappe(f, n, 22, mat, ep)
@modele(tex=1024, tris=9000)
def bh_plastron_metal():
    a = acier("plaque", "6e6b66", .45, rayon=.0025, rouille=.5, usure=.7, sale=.8, rayures=.7); p = peint("panneau", "6b2a20", rayon=.0025, usure=.9, rouille=.5); c = tissu("sangle", "3a2c1f", 700., .5, rayon=.002); b = acier("boucle", "8d8a83", .35, rayon=.0012)
    P1 = [(-.13, 0), (.13, 0), (.15, .1), (.165, .22), (.12, .36), (.065, .4), (-.065, .4), (-.12, .36), (-.165, .22), (-.15, .1)]; tole_bombee(a, P1, .17, -.02, g=1); tole_bombee(p, [(-.1, .04), (.1, .04), (.11, .17), (-.11, .17)], .172, -.0245, g=2); tole_bombee(a, [(-.12, .2), (.12, .2), (.09, .33), (-.09, .33)], .172, -.025, g=5)
    k = len(PIECES); tole_bombee(a, P1, .17, -.02, g=9); deplace(depuis(k), (0, 0, 0), (0, 0, 180)); deplace(depuis(k), (0, .27, 0))
    for s in (-1, 1):
        [nappe(lambda u, v, z=z: (s * (.145 + .03 * sin(pi * u)), .05 + .19 * u - .02, z + (v - .5) * .035), 10, 2, c, .003) for z in (.08, .19)]; nappe(lambda u, v: (s * (.085 + (v - .5) * .045), .02 + .24 * u, .385 + .055 * sin(pi * u)), 14, 3, c, .004); [boite((.006, .03, .042), (s * .172, .12, z), b, .001) for z in (.08, .19)]
        k = len(PIECES)
        for i in range(3): nappe(lambda u, v, i=i: ((.075 - .008 * i) * sin((u - .5) * 2.4), -.01 * i - .075 * cos((u - .5) * 2.4) * 0 + (v - .5) * .09, .055 * cos((u - .5) * 2.4) - .022 * i), 12, 4, a, .0022); deplace(depuis(k), (0, -.0, 0))
        deplace(depuis(k), (0, 0, 0), (0, s * 28, 0)); deplace(depuis(k), (s * .165, .12, .345))
    [rivet((.17 * sin(x / .17), -.026 - .17 * cos(x / .17) + .17, z), .005, b, "-y") for x in (-.09, .09) for z in (.055, .155, .215, .315)]
def panneau_img(nom="panneau", **k):
    def et(d, w, h, P): d.rectangle((0, 0, w, h), fill="#a3241b"); d.ellipse((6, 6, w - 6, h - 6), outline="#d9d4c8", width=16); d.rectangle((w * .16, h * .41, w * .84, h * .59), fill="#d9d4c8")
    return image(nom, 640, 640, et, **{**dict(rayon=.003, usure=.8, sous=("8b8882", 1, .45), rouille=.45, rayures=.8, rug=.45, sale=.5), **k})
@modele(tex=1024, tris=5000)
def bh_panneau():
    e = panneau_img(); a = acier("alu", "8f8d87", .45, rayon=.003, rouille=.25, usure=.4); R = .3; Z = .85
    def f(q): return lambda u, v: (R * u * cos(2 * pi * v), q - .006 * noise.noise(Vector((u * cos(2 * pi * v) * 2, u * sin(2 * pi * v) * 2, 3))) * 2 + .03 * max(0, u * cos(2 * pi * v) - .55) ** 1.5, Z + R * u * sin(2 * pi * v))
    o = nappe(f(-.03), 12, 48, e); uv = o.data.uv_layers.new(name="img")
    for l in o.data.loops: c = o.data.vertices[l.vertex_index].co; uv.data[l.index].uv = (.5 + c.x / R / 2, .5 + (c.z - Z) / R / 2)
    dos = nappe(f(-.0275), 12, 48, a); dos.data.flip_normals() if dos.data.polygons[0].normal.y < 0 else None; nappe(lambda u, v: (R * 1.004 * cos(2 * pi * v), f(-.032)(1, v)[1] + u * .012, Z + R * 1.004 * sin(2 * pi * v)), 1, 48, a, .002); cyl(.026, 1.16, (0, .016, .58), a, seg=20); [boite((.1, .03, .03), (0, -.01, Z + z), a, .004) for z in (-.14, .14)]; [boulon((x, -.036, Z + z), .009, a, "-y") for x in (-.04, .04) for z in (-.14, .14)]
    if o.data.polygons[0].normal.y > 0: o.data.flip_normals()
@modele(tex=1024, tris=8000)
def bh_kilt_panneau():
    e = [peint("t%d" % i, c, rayon=.002, usure=.9, rouille=.45, rayures=.8) for i, c in enumerate(("9a8420", "7a2a20", "a9a79e", "2d4f74"))]; c = tissu("ceinture", "3a2c1f", 700., .6, rayon=.002); b = acier("boucle", "8d8a83", .35, rayon=.0012, rouille=.2); n = 9
    tube([(.15 * cos(t), .115 * sin(t), .3) for t in [2 * pi * i / 28 for i in range(28)]], .02, c, 8, 0, True, plat=.35); boite((.06, .012, .055), (0, -.127, .3), b, .003)
    for i in range(n):
        t = 2 * pi * (i + .5) / n - pi / 2; k = len(PIECES); L = .25 + .03 * sin(i * 2.7); nappe(lambda u, v, i=i, L=L: ((u - .5) * (.1 + .035 * v), .012 * cos((u - .5) * 3) + .003 * noise.noise(Vector((u * 4, v * 6, i))), -v * L), 6, 10, e[(i * 3) % 4], .0025); [rivet((x, -.0, -.02), .005, b, "-y") for x in (-.03, .03)]; deplace(depuis(k), (0, 0, 0), (-13, 0, 0)); deplace(depuis(k), (.152 * cos(t), .118 * sin(t), .295), (0, 0, math.degrees(t) + 90))
@modele(tex=1024, tris=13000)
def bh_casque_os():
    """calotte de cuir bardée de côtes, os frontal et crocs, le tout ligaturé"""
    m = mat_os(); cu = M("cuir", "50351f", col2="352213", rug=.7, rayon=.002, usure=.6, sous=("8d6a45", 0, .8), relief=.4, ech_relief=500, sale=.6); li = tissu("lien", "6e5a3a", 1500., 1.2, rayon=.001, sale=.6); A, B, C = .088, .104, .125
    D = lambda th, ph, e=0.: ((A + e) * sin(th) * cos(ph), (B + e) * sin(th) * sin(ph), .02 + (C + e) * cos(th))
    nappe(lambda u, v: tuple(Vector(D(u * pi / 2 * 1.04, 2 * pi * v)) * (1 + .012 * noise.noise(Vector((u * 5, cos(2 * pi * v) * 3, sin(2 * pi * v) * 3))))), 22, 48, cu, .003)
    for i in range(9):                                                                     # côtes d'avant en arrière
        x = (i - 4) / 4 * .92; a = math.asin(x) ; q = cos(a); P = [(A * x * 1.03, (B * q + .005) * -cos(t), .022 + (C * q + .005) * sin(t)) for t in np.linspace(.06, pi - .06, 22)]
        tube(P, [.0062 + .0022 * abs(cos(t)) ** 3 + .0007 * sin(i * 3 + k) for k, t in enumerate(np.linspace(0, pi, 22))], m, 10, plat=.72)
    for e in (.55, .98, 1.3):                                                              # ligatures en travers
        tube([(A * 1.09 * cos(t) if 0 else (A + .0115) * -cos(t), -B * cos(e + .28) * .98, .022 + ((C * sin(e + .28)) * sin(t) + .0095)) for t in np.linspace(.32, pi - .32, 26)], .0022, li, 6)
    front = [((A + .010) * sin(t), -(B + .011) * cos(t), .026 + .007 * cos(t * 2) + .006 * abs(sin(t * 3))) for t in np.linspace(-1.25, 1.25, 26)]; tube(front, [.009 + .005 * math.exp(-((t / .5) ** 2)) + .003 * math.exp(-(((abs(t) - 1.1) / .15) ** 2)) for t in np.linspace(-1.25, 1.25, 26)], m, 14, plat=.75)
    tube([((A + .006) * cos(t), (B + .006) * sin(t), .014) for t in [2 * pi * k / 40 for k in range(40)]], .009, cu, 8, 0, True, plat=.4)
    for t in np.linspace(-.95, .95, 8): x, y = (A + .016) * sin(t), -(B + .017) * cos(t); L = .026 + .012 * abs(t); tube([(x, y, .026), (x * 1.03, y * 1.045, .026 - L * .5), (x * 1.0, y * 1.02, .026 - L)], [.0056, .0044, .0008], m, 9)
    for s_ in (-1, 1): tube([(s_ * (A + .008), .0, .03), (s_ * (A + .03), -.012, .046), (s_ * (A + .044), -.045, .074), (s_ * (A + .038), -.08, .108)], [.0125, .0105, .007, .0012], m, 14); nappe(lambda u, v, s_=s_: (s_ * (A + .003 - .02 * u * u), .0 + (v - .5) * (.075 - .035 * u), .016 - .085 * u), 10, 6, cu, .003); [tube([(s_ * (A + .0085) + .0135 * cos(t) * 0, .0135 * cos(t), .032 + .0135 * sin(t)) for t in [2 * pi * k / 14 for k in range(14)]], .002, li, 6, 0, True)]
def drape(mat, f, nu=40, nv=40, ep=.002): return nappe(f, nu, nv, mat, ep)
@modele(tex=1024, tris=8000)
def bh_bandana():
    def mot(s, co, c, r, me, h): v = s.voronoi(co, 42.); q = s.math("MULTIPLY", s.rampe(v, .3, .24), .75); w = s.rampe(s.voronoi(co, 95., "DISTANCE_TO_EDGE"), .03, .07); return s.mix(q, c, _lin2("c9beab")), .92, 0., s.math("ADD", h, s.math("MULTIPLY", s.bruit(co, 900., 3), .5))
    m = M("coton", "6a1f1a", col2="4b1613", motif=mot, rug=.92, ech=20, var=.5, usure=.4, sous=("a5655c", 0, .95), rayon=.002, sale=.4)
    def f(u, v): x = (u - .5) * 2; w = (1 - abs(x)); y = -.085 * cos(x * 1.5) + .05; z = .16 - (.19 * w ** .85 + .02) * v + .01 * (1 - x * x); pl = .006 * sin(v * 11 + x * 6) * w + .004 * noise.noise(Vector((x * 5, v * 5, 1))); return (.105 * sin(x * 1.5) * (1 + .1 * v * w), y - pl - .02 * v * w, z)
    drape(m, f, 60, 26, .0015); tube([(.1, .042, .155), (.05, .078, .16), (0, .088, .157), (-.05, .078, .16), (-.1, .042, .155)], [.007, .01, .008, .01, .007], m, 10, plat=.7); boite((.03, .024, .026), (0, .096, .157), m, .009, 3); [nappe(lambda u, v, s=s: (s * (.012 + .055 * u) + (v - .5) * .022 * (1 - .6 * u), .1 + .012 * sin(u * 4), .155 - .075 * u + .004 * sin(v * 6)), 12, 5, m, .0015) for s in (-1, 1)]
@modele(tex=1024, tris=8000)
def bh_bonnet():
    def mot(s, co, c, r, me, h): return c, .95, 0., s.math("ADD", h, s.math("MULTIPLY", s.bruit(co, 700., 3), .6))
    m = M("laine", "34434e", col2="222d35", motif=mot, rug=.95, ech=60, var=.6, usure=.4, sous=("5f7079", 0, .95), rayon=.003, sale=.4, relief=.5)
    def f(u, v): t = 2 * pi * v; a = u * pi / 2; r = .088 * sin(a) ** .8; z = .05 + .105 * cos(a) ** .9; c = .0022 * abs(sin(t * 32)) * min(1, u * 4); q = 1 + .03 * noise.noise(Vector((cos(t) * 2, sin(t) * 2, z * 20))); return ((r + c) * cos(t) * q, (r + c) * 1.12 * sin(t) * q, z + .008 * noise.noise(Vector((cos(t) * 2, sin(t) * 2, 4))) * (1 - u))
    drape(m, f, 22, 128, .003)
    def g(u, v): t = 2 * pi * v; c = .0032 * abs(sin(t * 24)); r = .0905 + .006 * sin(pi * u) + c; return (r * cos(t), r * 1.12 * sin(t), .004 + .056 * u + .003 * sin(t * 2))
    drape(m, g, 8, 144, .005)
@modele(tex=1024, tris=9000)
def bh_baies():
    r = M("baie", "5e1016", col2="2c060b", rug=.22, ech=40, var=.6, usure=0, sale=.25, crasse="1a0405", rayon=.002, relief=.1); n_ = M("myrtille", "242a44", col2="13162a", rug=.5, ech=60, var=.7, usure=.0, sale=.2, rayon=.002, poussiere=.15)
    def mot(s, co, c, r_, me, h): v = s.voronoi(co, 130., "DISTANCE_TO_EDGE"); q = s.rampe(v, .05, .0); return s.mix(s.math("MULTIPLY", q, .5), c, _lin2("7f9a4a")), .5, 0., s.math("ADD", h, s.math("MULTIPLY", q, -.8))
    fe = M("feuille", "3c5a22", col2="25390f", motif=mot, ech=30, var=.7, usure=0, sale=.3, rayon=.002); ti = M("tige", "4c3c22", rayon=.001, sale=.3)
    def baie(c, R, m, i):
        k = len(PIECES); tour([(0, -R), (R * .5, -R * .87), (R * .87, -R * .5), (R, 0), (R * .87, R * .5), (R * .5, R * .85), (R * .3, R * .93), (R * .2, R * .8), (0, R * .76)], m, 16, lisse=80); [boite((R * .1, R * .42, R * .06), (R * .28 * cos(t), R * .28 * sin(t), R * .95), ti if m is r else m, R * .02, 1, (20, 0, math.degrees(t) - 90)) for t in [2 * pi * j / 5 for j in range(5)]]; deplace(depuis(k), c, ((i * 67) % 90 - 45, (i * 41) % 80 - 40, i * 50))
    for i, (x, y, z) in enumerate([(0, 0, .009), (.019, .004, .009), (-.017, .009, .009), (.006, -.018, .009), (-.013, -.012, .009), (.012, .021, .009), (.0, .01, .024), (.009, -.007, .023), (-.01, -.002, .022), (.03, -.013, .008), (-.032, -.004, .008), (.002, .004, .037)]): baie((x, y, z), .0092, r, i)
    for i, (x, y) in enumerate(((.036, .012), (-.026, -.022), (.022, -.032), (-.03, .024), (.044, -.004))): baie((x, y, .0068), .0068, n_, i + 20)
    for i, (x, y, a, L) in enumerate(((-.03, .02, 150, .055), (.03, .02, 25, .06), (.0, -.03, -80, .05), (-.02, .04, 100, .045))):
        k = len(PIECES); nappe(lambda u, v: (u * L, (v - .5) * L * .55 * sin(pi * u ** .8) ** .8 * (1 + .06 * sin(u * 60)), .003 + .012 * sin(u * 2.4) + .006 * abs(v - .5) * 2 * sin(pi * u)), 24, 6, fe, .0006); deplace(depuis(k), (x, y, .0), (0, 0, a))
    tube([(-.01, .03, .03), (-.02, .045, .035), (-.045, .06, .025)], .0012, ti, 6)
@modele(tex=1024, tris=6000)
def bh_chocolat():
    c = M("chocolat", "3b2015", col2="28150d", rug=.42, ech=40, var=.5, usure=.4, sous=("5b3826", 0, .5), sale=.2, rayon=.0015, relief=.1); al = M("alu", "a9a8a4", metal=1, rug=.3, ech=90, var=.4, relief=1.2, ech_relief=320, usure=0, sale=.4, rayon=.002)
    def et(d, w, h, P): d.rectangle((0, 0, w, h), fill="#4a1d14"); d.rectangle((w * .06, h * .1, w * .94, h * .9), outline="#c9a45c", width=6); d.text((w / 2, h * .42), "NOIR", font=P(150), fill="#d8b56a", anchor="mm"); d.text((w / 2, h * .72), "RATION DE L'ÎLE · 100 g", font=P(38), fill="#d8b56a", anchor="mm")
    e = image("papier", 700, 420, et, rayon=.0012, usure=.6, sale=.4, rug=.6); b = M("dessous", "4a1d14", rayon=.0012, rug=.6); boite((.098, .068, .0105), (-.028, 0, .0055), b, .0015); decal(.097, .067, (-.028, 0, .0109), e, (0, 0, 0)); boite((.062, .062, .0045), (.05, 0, .004), c, .001)
    [boite((.0125, .013, .005), (.0285 + i * .0145 + .0, -.0225 + j * .015, .0078), c, .0018, 2, effile=(.82, .82)) for i in range(4) for j in range(4) if (i, j) not in ((3, 3), (3, 2), (2, 3))]
    [nappe(lambda u, v, s=s: (.02 + .06 * u + .004 * sin(v * 9), s * (.031 + .012 * v), .002 + .013 * v + .004 * noise.noise(Vector((u * 8, v * 5, s)))), 18, 5, al, .0004) for s in (-1, 1)]; nappe(lambda u, v: (.02 + .006 * v * sin(u * 20) - .004 * v, (u - .5) * .068, .0085 + .012 * v), 20, 4, al, .0004); boite((.012, .013, .009), (.092, .028, .005), c, .0015, 2, (0, 0, 30))
def poisson(cuit):
    def f():
        def mot(s, co, c, r, me, h):
            sep = s.n("ShaderNodeSeparateXYZ"); s.l(co, sep.inputs[0]); z = sep.outputs["Z"]; v = s.voronoi(s.echelle(co, (150, 105, 150)), 1.); d = s.rampe(z, .004, .022); ve = s.rampe(z, -.004, -.02); g = s.rampe(s.bruit(co, 60., 5, .7), .56, .64)
            dos, fl, vt = (("4a2a14", "8a5527", "b58344") if cuit else ("33402f", "8d948b", "c6c3b4")); q = s.mix(ve, s.mix(d, _lin2(fl), _lin2(dos)), _lin2(vt)); q = s.mix(s.math("MULTIPLY", g, s.math("MULTIPLY", d, .8)), q, _lin2("1c1a14" if not cuit else "1d0f07")); q = s.mix(s.math("MULTIPLY", s.rampe(v, .35, .6), .35), q, _lin2("1c1f1a" if not cuit else "2a1509"))
            if cuit: b = s.rampe(s.onde(s.echelle(co, (0, 1, .35)), 14., 1.5, "Y"), .8, .93); q = s.mix(s.math("MULTIPLY", b, .85), q, _lin2("120a05"))
            return q, (.55 if cuit else .28), 0., s.math("ADD", s.math("MULTIPLY", h, .4), s.math("MULTIPLY", s.rampe(v, .6, .2), .7))
        m = M("poisson", "888888", motif=mot, usure=0, sale=.3, rayon=.002, crasse="1b130c"); na = M("nageoire", "6b5a3e" if not cuit else "4a2a12", col2="3f3524" if not cuit else "1d0f07", rug=.45, usure=0, sale=.3, rayon=.001); oe = M("oeil", "0b0b0b" if not cuit else "b9b09a", rug=.1, usure=0, sale=0, rayon=.001); ir = M("iris", "a8924a" if not cuit else "8d8468", rug=.25, usure=0, sale=0, rayon=.001); L = .27
        H = lambda u: .0345 * (max(0., math.sin(pi * min(1, u * 1.02) ** .62)) ** .8 * (1 - .12 * u) + .0) + .0085 * min(1, u * 8) * (u > .5) * 1. if u < .97 else .009
        prof = lambda u: float(np.interp(u, (0, .02, .06, .14, .28, .42, .6, .76, .88, .94, 1.), (.0015, .008, .0155, .0245, .0325, .034, .028, .017, .0095, .0092, .0105)))
        def co_(u, v): t = 2 * pi * v; h = prof(u); w = h * (.5 if u < .9 else .5 * (1 - (u - .9) * 8.5)); z = sin(t) * h * (1.06 if sin(t) < 0 else .94); return (cos(t) * w * (1 - .18 * abs(sin(t)) ** 3) + .006 * sin(u * 5) * u, -L / 2 + u * L * .86, z - .002 * (u < .1))
        nappe(co_, 60, 32, m)
        def nag(p, n=14, k=4):                                                             # nageoire rayonnée
            return nappe(lambda u, v: tuple(Vector(p(u, v)) + Vector((.0009 * sin(u * 60) * v, 0, 0))), n, k, na, .0008)
        nag(lambda u, v: (.006 * sin(5), L * .345 + .052 * v * (1 - .38 * (1 - abs(2 * u - 1)) ), (u - .5) * (.016 + .066 * v)), 24, 8); nag(lambda u, v: (.0, -.02 + .062 * u + .016 * v, .028 - .0145 * u + .0245 * v * (1 - .55 * u)), 20, 5); nag(lambda u, v: (.002, .03 + .028 * u + .012 * v, -.0165 + .005 * u - .0195 * v * (1 - .6 * u)), 12, 4); nag(lambda u, v: (.001, .058 + .011 * u + .008 * v, .011 - .002 * u + .0125 * v), 6, 3)
        for s in (-1, 1):
            nag(lambda u, v, s=s: (s * (.0125 + .015 * v), -.066 + .03 * v, -.006 - .013 * u - .006 * v), 8, 5); nag(lambda u, v, s=s: (s * (.006 + .006 * v), -.012 + .022 * v, -.028 - .014 * v), 6, 3)
            k = len(PIECES); tour([(0, 0), (.0052, 0), (.005, .0012), (.0034, .0018), (0, .0019)], ir, 18); tour([(0, .0017), (.0029, .0018), (.0022, .0027), (0, .003)], oe, 16, lisse=80); deplace(depuis(k), (s * .0084, -L / 2 + .026, .0055), (0, s * 90, 0)); tube([(s * (.0128 - .0025 * abs(q)), -L / 2 + .052 - .008 * q * q, .019 * q) for q in np.linspace(-1, .9, 9)], .0008, oe if not cuit else na, 6, 2)
        tube([(s_ * .0045, -L / 2 + .004 + .008 * abs(s_), -.0035) for s_ in np.linspace(-1, 1, 7)], .0006, oe if not cuit else na, 5, 2); deplace(PIECES, (0, 0, 0), (0, 86, 0))
    return f
for n, c in (("bh_poisson_cru", False), ("bh_poisson_cuit", True)): TOUT[n] = (poisson(c), dict(tex=1024, tris=7000))

# ---------------------------------------------------------------- jeux du camp des nomades
def disque_image(r, c, mat, rot=(90, 0, 0), seg=96):
    """rond portant une image ; rot par défaut : face vers -Y"""
    bm = bmesh.new(); uv = bm.loops.layers.uv.new("img"); V = [bm.verts.new((r * cos(2 * pi * i / seg), r * sin(2 * pi * i / seg), 0)) for i in range(seg)]; f = bm.faces.new(V)
    for l in f.loops: l[uv].uv = (.5 + l.vert.co.x / r / 2, .5 + l.vert.co.y / r / 2)
    m = Matrix.Translation(Vector(c)) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4(); bmesh.ops.transform(bm, matrix=m, verts=bm.verts); return _pose(bm, mat, "disque")
CASES = [0, 2, 0, 0, 3, 0, 0, 2, 0, 0, 10, 0, 0, 0, 0, 0, 2, 0, 0, 0]      # même ordre que Deployable.Wheel
@modele(tex=2048, tris=9000)
def bh_roue_disque():
    from PIL import Image as Im, ImageDraw as Dr
    w = bois("bois", "6d5336", "3a2a1a", .8, "Z", rayon=.006, usure=.7); a = acier("fer", "5d5a55", .45, rouille=.5, rayon=.004); la = acier("laiton", "a5824a", .34, usure=.4, sous=("d9b56a", 1, .2), rayon=.003); R = .93
    def et(d, W, H, P):
        c = W / 2; T = {0: ("#3b3a36", "#2c2b28"), 2: ("#3f6b46",) * 2, 3: ("#34587f",) * 2, 10: ("#b98a25",) * 2}; im = d._image
        for i, n in enumerate(CASES): m = -90 + i * 18; d.pieslice((0, 0, W, H), m - 9, m + 9, fill=T[n][i % 2])
        for i in range(20): t = math.radians(-90 + i * 18 + 9); d.line((c, c, c + c * cos(t), c + c * sin(t)), fill="#c8b48a", width=9)
        for k in (.985, .60): d.ellipse((c - c * k, c - c * k, c + c * k, c + c * k), outline="#c8b48a", width=10)
        d.ellipse((c - c * .33, c - c * .33, c + c * .33, c + c * .33), fill="#6e2f24", outline="#c8b48a", width=12)
        for i, n in enumerate(CASES):
            t = Im.new("L", (420, 420), 0); q = Dr.Draw(t); q.text((210, 210), "x%d" % n if n else "0", font=P(150 if n else 110), fill=255, anchor="mm"); t = t.rotate(-i * 18, resample=Im.BICUBIC); an = math.radians(-90 + i * 18); x, y = c + c * .79 * cos(an), c + c * .79 * sin(an); im.paste(Im.new("RGB", (420, 420), "#e6d8b2" if n else "#8f8570"), (int(x - 210), int(y - 210)), t)
    face = image("face", 2048, 2048, et, rayon=.006, usure=.75, sale=.6, rug=.62, sous=("6d5336", 0, .85))
    cyl(R, .04, (0, 0, 0), w, "y", 96, .004); disque_image(R - .004, (0, -.0206, 0), face); cyl(R, .012, (0, .03, 0), w, "y", 64, .003)
    tube([(R * cos(t), 0, R * sin(t)) for t in [2 * pi * k / 80 for k in range(80)]], .026, a, 10, 0, True, plat=.55)
    for i in range(20): t = pi / 2 - (i + .5) * pi / 10; cyl(.0085, .075, (R * .955 * cos(t), -.045, R * .955 * sin(t)), la, "y", 12, .003)
    tour([(0, .075), (.03, .072), (.05, .058), (.055, .04), (.12, .032), (.125, .02), (.125, 0)][::-1], la, 40, (0, -.02, 0), (90, 0, 0)); [boulon((.095 * cos(t), -.053, .095 * sin(t)), .009, a, "-y") for t in [pi / 3 * k for k in range(6)]]
    [cyl(.017, .55, (.3 * cos(t), .042, .3 * sin(t)), a, (90, 0, 0) if 0 else (0, 90 - math.degrees(t), 0), 10, .003) for t in (pi / 4, 3 * pi / 4, 5 * pi / 4, 7 * pi / 4)]
@modele(tex=2048, tris=9000)
def bh_roue_pied():
    w = bois("bois", "7a5f3f", "3f2d1c", .8, "Z", rayon=.007, usure=.7); wx = bois("boisx", "6d5336", "3a2a1a", .8, "X", rayon=.007, usure=.7); a = acier("fer", "5d5a55", .45, rouille=.6, rayon=.004); cu = M("cuir", "6a2a1e", rug=.7, rayon=.002, usure=.5, sale=.5); am = [M("ampoule%d" % k, c, rug=.2, usure=0, sale=.5) for k, c in enumerate(("c9b98a", "8a5a3a"))]
    for y in (-.33, .33): boite((1.5, .12, .1), (0, y, .05), wx, .01)
    for x in (-.55, .55): boite((.12, .78, .09), (x, 0, .135), bois("boisy", "6d5336", "3a2a1a", .8, "Y", rayon=.007, usure=.7) if x < 0 else MATS["boisy"], .01)
    for s_ in (-1, 1): boite((.12, .11, 3.0), (s_ * .13, .13, 1.62), w, .01); tube([(s_ * .6, .13, .16), (s_ * .19, .13, 1.15)], .042, w, 10, 0); boite((.09, .4, .05), (s_ * .13, .17, .2), MATS["boisy"], .008)
    [boite((.42, .035, .13), (0, .06, z), wx, .006) for z in (.75, 1.35)]; boite((.4, .1, .16), (0, .13, 2.05), wx, .008); cyl(.028, .3, (0, .02, 2.05), a, "y", 20, .003); [cyl(.06, .02, (0, y, 2.05), a, "y", 24, .003) for y in (.075, .19)]
    boite((.5, .12, .1), (0, .12, 3.12), wx, .008); boite((.07, .3, .07), (0, -.02, 3.12), wx, .006); nappe(lambda u, v: ((v - .5) * (.075 - .05 * u), -.165 + .006 * sin(u * 5), 3.12 - .17 * u), 10, 4, cu, .007); [boulon((x, -.173, 3.1), .008, a, "-y") for x in (-.018, .018)]
    def et(d, W, H, P): d.rectangle((0, 0, W, H), fill="#6e2f24"); d.rectangle((16, 16, W - 16, H - 16), outline="#d8c594", width=8); d.text((W / 2, H * .3), "TENTE TA CHANCE", font=P(92), fill="#e6d8b2", anchor="mm"); d.text((W / 2, H * .7), "x2   x3   x10", font=P(110), fill="#e0b545", anchor="mm")
    boite((1.02, .03, .36), (0, .035, .72), w, .006); decal(.98, .32, (0, .0185, .72), image("affiche", 1200, 392, et, rayon=.006, usure=.8, sale=.55, sous=("7a5f3f", 0, .85)))
    for s_ in (-1, 1):
        for i in range(5): z = 1.0 + i * .42; tour([(0, -.032), (.012, -.03), (.019, -.012), (.014, .012), (.012, .03), (0, .03)], am[i % 2], 12, (s_ * .205, .06, z), (0, s_ * 90, 0)); tube([(s_ * .195, .13, z), (s_ * .197, .1, z), (s_ * .2, .075, z)], .006, a, 6, 2)
        tube([(s_ * .197, .1, .95 + k * .1) for k in range(20)], .004, a, 6, 2)
@modele(tex=2048, tris=14000)
def bh_table_cartes():
    w = bois("bois", "5f422a", "2f2015", .8, "X", rayon=.006, usure=.6); wz = bois("boisz", "5a3f29", "2d1f14", .8, "Z", rayon=.006, usure=.6); cu = M("cuir", "3d241a", col2="2a1811", rug=.55, rayon=.004, usure=.55, sous=("8a6242", 0, .8), ech_relief=300, relief=.35, sale=.5); a = acier("fer", "5d5a55", .45, rouille=.4, rayon=.003)
    X, Y, H = .86, .56, .8; E = lambda t, k=0.: ((X + k) * abs(cos(t)) ** .72 * (1 if cos(t) >= 0 else -1), (Y + k) * abs(sin(t)) ** .72 * (1 if sin(t) >= 0 else -1))
    def et(d, W, HH, P):
        for i in range(9000): x, y = random.random() * W, random.random() * HH; g = random.randint(-9, 9); d.line((x, y, x + 5, y + 2), fill=(34 + g, 78 + g, 52 + g))
        d.arc((W * .1, -HH * .55, W * .9, HH * .72), 18, 162, fill="#c9b56e", width=8); d.arc((W * .13, -HH * .55, W * .87, HH * .66), 18, 162, fill="#c9b56e", width=4); d.text((W / 2, HH * .5), "VINGT-ET-UN PAIE 3 POUR 2", font=P(66), fill="#d8c987", anchor="mm")
        for k in range(5): x = W * (.2 + .15 * k); y = HH * (.80 + .05 * (1 - abs(k - 2))); d.rounded_rectangle((x - 62, y - 82, x + 62, y + 82), 14, outline="#d8c987", width=6)
    tap = image("tapis", 1720, 1120, et, fond="#224e34", rug=.95, usure=.3, sous=("5d7a5f", 0, .95), relief=.2)
    plaque([E(2 * pi * k / 64) for k in range(64)], .035, w, (0, 0, H - .02), b=.006); tube([(*E(2 * pi * k / 48, .035), H + .012) for k in range(48)], .052, cu, 14, 2, True, plat=.62); plaque([E(2 * pi * k / 64, .03) for k in range(64)], .07, w, (0, 0, H - .065), b=.01)
    bm = bmesh.new(); uv = bm.loops.layers.uv.new("img"); f = bm.faces.new([bm.verts.new((*E(2 * pi * k / 64, -.004), H + .0006)) for k in range(64)])
    for l in f.loops: l[uv].uv = (.5 + l.vert.co.x / X / 2, .5 + l.vert.co.y / Y / 2)
    _pose(bm, tap, "tapis")
    tour([(.26, 0), (.27, .02), (.25, .05), (.1, .1), (.07, .2), (.085, .4), (.07, .55), (.12, .68), (.24, .73)], wz, 28); [boite((.36, .1, .06), (.24 * cos(t), .24 * sin(t), .03), w, .012, rot=(0, 0, math.degrees(t))) for t in (pi / 4, 3 * pi / 4, 5 * pi / 4, 7 * pi / 4)]
    def carte(v, r):
        def g(d, W, HH, P): c = "#a02a22" if r else "#1c1b1a"; d.rectangle((4, 4, W - 4, HH - 4), outline="#a89c80", width=3); d.text((W * .2, HH * .15), v, font=P(56), fill=c, anchor="mm"); d.text((W * .8, HH * .85), v, font=P(56), fill=c, anchor="mm"); (d.polygon([(W / 2, HH * .32), (W * .7, HH / 2), (W / 2, HH * .68), (W * .3, HH / 2)], fill=c) if r else (d.ellipse((W * .28, HH * .42, W * .52, HH * .62), fill=c), d.ellipse((W * .48, HH * .42, W * .72, HH * .62), fill=c), d.ellipse((W * .38, HH * .3, W * .62, HH * .5), fill=c), d.polygon([(W / 2, HH * .5), (W * .6, HH * .7), (W * .4, HH * .7)], fill=c)))
        return image("carte" + v + "nr"[r], 220, 308, g, fond="#e7dfca", rayon=.002, sale=.35, usure=.3)
    def dos(d, W, HH, P): d.rectangle((14, 14, W - 14, HH - 14), fill="#7a2a24"); [d.line((x, 14, x + 130, HH - 14), fill="#b7736a", width=4) for x in range(-110, W, 26)]; d.rectangle((14, 14, W - 14, HH - 14), outline="#e7dfca", width=5); d.rectangle((0, 0, 13, HH), fill="#e7dfca"); d.rectangle((W - 13, 0, W, HH), fill="#e7dfca")
    D = image("dos", 220, 308, dos, fond="#e7dfca", rayon=.002, sale=.35); pa = M("tranche", "d9d0b8", rug=.8, usure=0, sale=.4); CX = lambda x, y, r, m, z=0.: (boite((.064, .09, .0008), (x, y, H + .0014 + z), pa, 0, 1, (0, 0, r)), decal(.063, .089, (x, y, H + .0021 + z), m, (0, 0, r)))
    K = [carte("A", False), carte("R", True), carte("9", True), carte("7", False), carte("10", False)]; CX(-.27, -.33, 6, K[0]); CX(-.235, -.315, -4, K[1], .001); CX(.02, -.39, 2, K[2]); CX(.055, -.37, -7, K[3], .001); CX(-.03, .2, 3, K[4]); CX(.05, .2, -2, D); boite((.064, .09, .018), (.42, .22, H + .0095), pa, .001, 1, (0, 0, 12)); decal(.063, .089, (.42, .22, H + .019), D, (0, 0, 12)); boite((.11, .15, .07), (.6, .2, H + .035), w, .006, rot=(0, 0, 12))
    J = [plastique("jeton%d" % i, k, rayon=.0012) for i, k in enumerate(("9a2f26", "2f4f77", "2f6a45", "1f1f1f", "cfc6ae"))]
    for x, y, n, c in ((-.42, -.3, 7, 0), (-.375, -.27, 4, 1), (-.41, -.25, 5, 4), (.2, -.33, 6, 2), (.25, -.31, 3, 3), (-.4, .24, 10, 0), (-.355, .24, 9, 1), (-.31, .24, 11, 2), (-.265, .24, 8, 3), (0, -.2, 2, 1)):
        for k in range(n): cyl(.0195, .0034, (x + random.uniform(-.0012, .0012), y + random.uniform(-.0012, .0012), H + .003 + k * .0036), J[c], "z", 18, .0006)
    v = M("verre", "5a4322", rug=.12, usure=0, sale=.4); tour([(0, .002), (.034, .002), (.036, .01), (.036, .13), (.03, .155), (.013, .18), (.0125, .22), (.015, .222), (.015, .236), (0, .236)], v, 20, (-.68, .02, H)); tour([(0, .003), (.026, .003), (.03, .08), (.027, .08), (.024, .012), (0, .012)], M("gobelet", "8f8d86", metal=1, rug=.4, sale=.6), 20, (.62, -.15, H))
    for sx in (-1, 1):
        for sy in (-1, 1):
            n0 = len(PIECES); cyl(.17, .035, (0, 0, .46), w, "z", 28, .008); tour([(0, .02), (.1, .018), (.155, .005), (.165, -.012)][::-1], cu, 28, (0, 0, .495)); [tube([(.11 * cos(t), .11 * sin(t), .45), (.165 * cos(t), .165 * sin(t), .0)], [.018, .015], wz, 10, 0) for t in [pi / 4 + pi / 2 * k for k in range(4)]]; tube([(.142 * cos(t), .142 * sin(t), .19) for t in [2 * pi * k / 24 for k in range(24)]], .008, a, 8, 0, True); deplace(depuis(n0), (sx * .62, sy * .88, 0), (0, 0, random.uniform(0, 90)))

# ---------------------------------------------------------------- barque, combinaison, veste, lingots
def interp(P, t, j):
    """valeur lissée entre les stations (t croissant, colonnes suivantes)"""
    for a, b in zip(P, P[1:]):
        if t <= b[0]: k = max(0., (t - a[0]) / (b[0] - a[0])); k = k * k * (3 - 2 * k) if j > 0 else k; return a[j] + (b[j] - a[j]) * k
    return P[-1][j]
def manche(P, mat, g, plis=.006, freq=9., nu=56, nv=60, ep=.0025):
    """fourreau de tissu : stations (z, rayon x, rayon y, décalage x, décalage y), avec plis en travers"""
    z0, z1 = P[0][0], P[-1][0]
    def f(u, v):
        t = 2 * pi * u; z = z0 + (z1 - z0) * v; q = Vector((cos(t) * 1.6 + g, sin(t) * 1.6, z * freq)); w = noise.noise(q) * plis * 1.5 + abs(noise.noise(q * 2.1 + Vector((4, 1, 0)))) * -plis * 1.6 + noise.noise(q * 5.) * plis * .25
        return (interp(P, z, 3) + (interp(P, z, 1) + w) * cos(t), interp(P, z, 4) + (interp(P, z, 2) + w) * sin(t), z)
    return nappe(f, nu, nv, mat, ep, True)
@modele(tex=2048, tris=16000, lod=(.4, .15))
def bh_barque():
    """barque de pêche à moteur, 4,7 m : coque à bouchains, membrures, bancs, avirons et hors-bord ; l'étrave vers -Y"""
    co = peint("coque", "31475a", rayon=.012, usure=.75, rouille=.0, sous=("6d5a44", 0, .8), rayures=.8, sale=.8, var=.4); li = peint("liston", "b9b2a0", rayon=.008, usure=.9, rouille=0, sous=("6d5a44", 0, .8), sale=.8); de = bois("dedans", "7d6a50", "44372a", 1.4, "Y", rayon=.006, sale=.8, usure=.4); ba = bois("banc", "8a7355", "4c3b29", 1.2, "X", rayon=.006, sale=.6, usure=.6)
    ca = peint("capot", "23272a", rayon=.006, usure=.5, rouille=0, rayures=.6); al = acier("alu", "8a8d8e", .4, rayon=.004, usure=.4, sale=.7); co2 = tissu("cordage", "9a8560", 500., 1.2, rayon=.004); gm = plastique("caoutchouc", "1b1b1b", rayon=.006); vt = plastique("bidon", "7d1f19", rayon=.006)
    # stations : y (de l'étrave à la poupe), demi-largeur au plat-bord, hauteur du plat-bord, demi-largeur au bouchain, hauteur du bouchain, hauteur de quille
    S = [(-2.55, .02, 1.02, .012, .62, .5), (-2.2, .34, .95, .17, .4, .22), (-1.6, .68, .85, .46, .27, .08), (-.8, .87, .77, .69, .2, .03), (.2, .92, .73, .76, .18, .02), (1.2, .89, .73, .74, .19, .03), (2.1, .8, .76, .68, .21, .05)]
    def coupe(y, w, e=0.):                                                                  # w de -1 à 1 : d'un plat-bord à l'autre
        a = abs(w); s_ = 1 if w >= 0 else -1; L, H, l, h, q = [interp(S, y, j) for j in range(1, 6)]
        if a < .5: k = a / .5; x, z = l * k, q + (h - q) * k ** 1.3
        else: k = (a - .5) / .5; x, z = l + (L - l) * k ** .8, h + (H - h) * k
        return (s_ * max(0., x - e), y, z + e * (1.2 if a < .5 else .3))
    ny = 40; Y = lambda v: -2.55 + 4.65 * v
    o = nappe(lambda u, v: coupe(Y(v), 2 * u - 1), 44, ny, co); i_ = nappe(lambda u, v: coupe(min(2.06, Y(v) + .06), 2 * u - 1, .035), 44, ny, de); redresse(o); i_.data.flip_normals() if False else None
    for q in (.62, .8):                                                                     # virures : clins en relief
        for s_ in (-1, 1): tube([coupe(Y(v), s_ * q, -.004) for v in np.linspace(.015, .995, 30)], .0085, co, 6, 0, plat=.6)
    for s_ in (-1, 1):
        tube([coupe(Y(v), s_, -.012) for v in np.linspace(0, 1, 34)], .03, li, 8, 0, plat=.75); tube([coupe(Y(v), s_ * .93, -.018) for v in np.linspace(.03, 1, 30)], .017, gm, 8, 0)
    tube([(0, -2.56, 1.06), (0, -2.56, .62), (0, -2.44, .38), (0, -2.1, .17), (0, -1.5, .055), (0, 0, .0), (0, 2.08, .03)], .026, li, 8, 10)
    nappe(lambda u, v: ((2 * u - 1) * (interp(S, 2.1, 3) + (interp(S, 2.1, 1) - interp(S, 2.1, 3)) * v ** .8) if v > 0 else (2 * u - 1) * .66, 2.1, .06 + (.76 - .06) * v), 12, 8, co, .045); boite((1.56, .07, .05), (0, 2.09, .775), li, .008); boite((.42, .09, .3), (0, 2.12, .66), ba, .008)
    for y in np.linspace(-1.95, 1.9, 9): tube([coupe(y, w, .042) for w in np.linspace(-.97, .97, 27)], .017, ba, 6, 0)        # membrures
    for k in range(5): x = (k - 2) * .2; boite((.18, 3.0, .018), (x, .35, .215 + .012 * abs(k - 2)), ba, .004, bosse=.002)      # plancher
    for y, z in ((-1.35, .56), (.0, .53), (1.35, .55)):
        L = interp(S, y, 1) - .07; boite((2 * L, .29, .035), (0, y, z), ba, .006, bosse=.003); [boite((.035, .2, .3), (s_ * L * .55, y, z - .16), ba, .005) for s_ in (-1, 1)]
    nappe(lambda u, v: ((2 * u - 1) * (interp(S, -2.45 + .62 * v, 1) - .03), -2.45 + .62 * v, interp(S, -2.45 + .62 * v, 2) - .035), 10, 8, ba, .02)
    tour([(0, 0), (.035, 0), (.035, .012), (.018, .02), (.018, .09), (.034, .1), (.034, .115), (0, .115)], al, 16, (0, -2.12, .905)); [tube([(.05 * cos(t * 1.9) * (1 + .1 * t), -1.98 + .11 * sin(t) , .93 + .004 * t) for t in np.linspace(0, 13, 60)], .009, co2, 6, 0)]
    for s_ in (-1, 1):                                                                      # avirons et dames de nage
        n0 = len(PIECES); cyl(.019, 2.0, (0, 0, 0), ba, "y", 12, .002); nappe(lambda u, v: ((u - .5) * (.07 + .09 * v ** .6), -1.0 - .5 * v, .006 * cos((u - .5) * 3)), 6, 10, li, .012); deplace(depuis(n0), (s_ * .33, .35, .605), (0, s_ * 6, s_ * 3)); x, y, z = coupe(-.55, s_); tour([(.012, -.05), (.012, .02), (.02, .03), (.012, .04), (0, .04)], al, 12, (x - s_ * .02, y, z + .02)); tube([(x - s_ * .02, y - .035, z + .11), (x - s_ * .02, y - .03, z + .07), (x - s_ * .02, y, z + .055), (x - s_ * .02, y + .03, z + .07), (x - s_ * .02, y + .035, z + .11)], .008, al, 8, 4)
    # hors-bord : capot, embase, hélice, barre franche
    n0 = len(PIECES); nappe(lambda u, v: ((.155 * (1 - .55 * abs(2 * v - 1) ** 3.2)) * cos(2 * pi * u) * (1 + .1 * cos(4 * pi * u)), (.235 * (1 - .5 * abs(2 * v - 1) ** 3.2)) * sin(2 * pi * u), .3 * v), 40, 20, ca, 0, True); boite((.31, .47, .025), (0, 0, .07), al, .01); boite((.2, .3, .02), (0, .02, .285), ca, .01); decal(.26, .07, (.158, 0, .17), image("marque", 512, 138, lambda d, w, h, P: d.text((w / 2, h / 2), "MISTRAL 15", font=P(84), fill="#d9d4c6", anchor="mm"), fond="#23272a", rayon=.002, usure=.4, sale=.5), (90, 0, 90))
    boite((.1, .17, .5), (0, .02, -.22), al, .02, 3); boite((.2, .3, .016), (0, .05, -.42), al, .006); tour([(0, -.17), (.03, -.13), (.045, -.05), (.045, .08), (.03, .13), (0, .15)], al, 18, (0, .02, -.62), (90, 0, 0)); boite((.03, .16, .22), (0, .03, -.52), al, .01); plaque([(-.07, 0), (.08, 0), (.03, -.16), (-.02, -.16)], .012, al, (0, .04, -.66), (90, 0, 90))
    for k in range(3): n1 = len(PIECES); nappe(lambda u, v: ((u - .5) * (.03 + .07 * sin(pi * min(1, v * .85 + .1))), (u - .5) * .05, .03 + .1 * v), 6, 8, al, .005); deplace(depuis(n1), (0, 0, 0), (0, k * 120, 0)); deplace(depuis(n1), (0, .19, -.62))
    boite((.16, .06, .22), (0, -.13, -.02), al, .01); tube([(0, -.2, .08), (0, -.42, .11), (.02, -.66, .13)], .016, al, 10, 4); tube([(.012, -.55, .121), (.022, -.72, .135)], .023, gm, 12, 2); deplace(depuis(n0), (0, 2.32, .78), (-4, 0, 0))
    boite((.26, .36, .2), (-.42, 1.78, .34), vt, .03, 3); cyl(.03, .03, (-.42, 1.7, .455), gm); tube([(-.42, 1.86, .45), (-.3, 2.0, .62), (-.08, 2.12, .84)], .008, gm, 8, 6)
@modele(tex=2048, tris=14000)
def bh_combinaison():
    """combinaison étanche debout, comme sur un cintre : toile enduite jaune, cagoule à visière, bottes et gants noirs, soudures plus claires"""
    t = M("toile", "a8922f", col2="7f6c20", rug=.5, rayon=.003, usure=.3, sous=("c9ba72", 0, .6), relief=.08, ech_relief=900, sale=.75, crasse="2c2412", var=.4); sd = M("soudure", "c2b255", rug=.42, rayon=.002, usure=.2, sous=("d8cd8d", 0, .5), sale=.6); no = plastique("caoutchouc", "191a1a", rayon=.003, usure=.45, sale=.7); al = acier("filtre", "5d6153", .5, rayon=.002, usure=.5); vi = M("visiere", "1c2326", rug=.1, usure=0, sale=.45, rayures=.0, rayon=.002)
    manche([(.8, .165, .125, 0, 0), (.9, .185, .14, 0, 0), (1.05, .175, .13, 0, 0), (1.25, .195, .138, 0, 0), (1.38, .205, .125, 0, .003), (1.46, .175, .11, 0, .006), (1.52, .115, .1, 0, .008), (1.58, .1, .1, 0, .0)], t, 1., .009, 8., 72, 72)
    for s_ in (-1, 1):
        manche([(.17, .078, .085, s_ * .125, 0), (.24, .1, .1, s_ * .125, 0), (.42, .09, .095, s_ * .118, .0), (.55, .098, .1, s_ * .11, -.012), (.75, .108, .115, s_ * .095, 0), (.88, .1, .125, s_ * .082, 0)], t, 3 + s_, .010, 11.)
        tour([(.0, 0), (.062, 0), (.07, .012), (.07, .03), (.063, .05), (.066, .12), (.078, .2), (.082, .205), (.076, .21)], no, 24, (s_ * .125, 0, .0)); n0 = len(PIECES); boite((.108, .27, .1), (0, -.055, .056), no, .042, 5, effile=(.86, .8)); boite((.118, .29, .022), (0, -.055, .011), no, .01, 3); deplace(depuis(n0), (s_ * .125, 0, 0), (0, 0, -s_ * 9))
        n0 = len(PIECES); manche([(-.6, .046, .05, 0, 0), (-.5, .06, .064, 0, 0), (-.32, .062, .068, 0, -.006), (-.27, .067, .072, 0, -.006), (-.1, .074, .08, 0, 0), (.0, .078, .086, -s_ * .012, 0), (.05, .062, .074, -s_ * .036, 0), (.085, .03, .045, -s_ * .06, 0), (.095, .004, .006, -s_ * .068, 0)], t, 7 + s_, .008, 12.); tour([(.04, -.69), (.046, -.62), (.054, -.57), (.058, -.565), (.05, -.56)], no, 20)
        boite((.052, .088, .1), (0, 0, -.725), no, .02, 3, effile=(1.05, .95)); [tube([(0, y, -.755), (s_ * -.004, y * 1.06, -.8), (s_ * -.014, y * 1.03 - .008, -.845 + abs(y + .01) * .5)], [.0135, .0125, .0095], no, 10, 4) for y in (-.034, -.012, .011, .033)]; tube([(0, -.04, -.69), (0, -.066, -.735), (s_ * -.006, -.068, -.78)], [.016, .0145, .011], no, 10, 4); deplace(depuis(n0), (s_ * .205, 0, 1.4), (0, -s_ * 9, 0))
    H = lambda th, ph, e=0.: ((.125 + e) * sin(th) * cos(ph), -.005 + (.14 + e) * sin(th) * sin(ph), 1.665 + (.165 + e) * cos(th))
    nappe(lambda u, v: tuple(Vector(H(.03 + v * 2.55, 2 * pi * u)) + Vector((0, 0, 0)) + Vector((cos(2 * pi * u), sin(2 * pi * u), 0)) * (.012 * noise.noise(Vector((cos(2 * pi * u) * 3, sin(2 * pi * u) * 3, v * 9))))), 56, 40, t, .003, True)
    nappe(lambda u, v: H(1.2 + .72 * v, -pi / 2 + (u - .5) * 1.75, .010 + .008 * (1 - (2 * v - 1) ** 2)), 30, 14, vi, .003); tube([H(1.56 + .4 * sin(a) * abs(sin(a)) ** -.3 if abs(sin(a)) > .01 else 1.56, -pi / 2 + .93 * cos(a) * abs(cos(a)) ** -.35 if abs(cos(a)) > .01 else -pi / 2, .012) for a in np.linspace(0, 2 * pi, 40, endpoint=False)], .009, no, 8, 0, True)
    n0 = len(PIECES); tour([(0, 0), (.034, 0), (.036, .006), (.036, .012), (.043, .014), (.043, .05), (.039, .056), (.02, .056), (.018, .052), (0, .052)], al, 28); [boite((.004, .004, .034), (.0435 * cos(a), .0435 * sin(a), .032), al, .001) for a in np.linspace(0, 2 * pi, 18, endpoint=False)]; deplace(depuis(n0), (0, 0, 0), (100, 0, 0)); deplace(depuis(n0), (0, -.135, 1.55))
    boite((.03, .012, .62), (0, -.142, 1.14), sd, .004, bosse=.003); boite((.012, .008, .6), (0, -.15, 1.14), al, .002); boite((.02, .012, .035), (0, -.155, 1.43), al, .003); tube([(.18 * cos(a), .13 * sin(a), 1.0 + .004 * sin(5 * a)) for a in np.linspace(0, 2 * pi, 40, endpoint=False)], .017, no, 8, 0, True, plat=.4); boite((.06, .014, .045), (0, -.14, 1.0), al, .003)
    decal(.09, .09, (.1, -.1555, 1.32), image("danger", 256, 256, lambda d, w, h, P: (d.polygon([(w / 2, 16), (w - 12, h - 28), (12, h - 28)], fill="#c9a51e", outline="#111111", width=12), d.text((w / 2, h * .64), "!", font=P(130), fill="#111111", anchor="mm")), fond="#a8922f", rayon=.002, usure=.4, sale=.5), (90, 0, 14))
@modele(tex=1024, tris=12000)
def bh_veste_panneau():
    """veste faite de panneaux routiers découpés, cousus sur une toile"""
    c = tissu("toile", "4a4031", 600., .8, rayon=.003, sale=.7); b = acier("rivet", "8d8a83", .35, rayon=.0012); sg = tissu("sangle", "33271b", 700., .5, rayon=.002); k0 = dict(rayon=.0025, usure=.85, sous=("8b8882", 1, .45), rouille=.5, rayures=.8, rug=.45, sale=.6)
    I = [image("jaune", 512, 512, lambda d, w, h, P: (d.rectangle((14, 14, w - 14, h - 14), outline="#1a1a1a", width=14), d.polygon([(w * .5, h * .14), (w * .84, h * .8), (w * .16, h * .8)], outline="#1a1a1a", width=26), d.text((w * .5, h * .59), "!", font=P(190), fill="#1a1a1a", anchor="mm")), fond="#b0912a", **k0),
         image("bleu", 512, 512, lambda d, w, h, P: (d.rectangle((14, 14, w - 14, h - 14), outline="#cfcbbf", width=12), d.text((w * .5, h * .5), "P", font=P(400), fill="#cfcbbf", anchor="mm")), fond="#2a4d78", **k0),
         image("blanc", 512, 512, lambda d, w, h, P: (d.ellipse((14, 14, w - 14, h - 14), outline="#9c251c", width=62), d.text((w * .5, h * .5), "50", font=P(230), fill="#1a1a1a", anchor="mm")), fond="#bcb8ac", **k0),
         image("rouge", 512, 512, lambda d, w, h, P: d.rectangle((40, h * .4, w - 40, h * .6), fill="#d0ccc0"), fond="#8f2219", **k0)]
    manche([(.0, .158, .098, 0, 0), (.12, .152, .092, 0, 0), (.3, .166, .098, 0, 0), (.43, .168, .09, 0, 0), (.5, .14, .074, 0, 0), (.525, .085, .062, 0, .004)], c, 2., .0025, 9., 64, 40, .004)
    def tole(m, pts, y0, g, dos=False, R=.17):
        n0 = len(PIECES); o = tole_bombee(m, pts, R, y0, g=g, dent=.006, ep=0.); xs = [p[0] for p in pts]; zs = [p[1] for p in pts]; uv = o.data.uv_layers.new(name="img")
        for l in o.data.loops: v = o.data.vertices[l.vertex_index].co; x = R * math.asin(max(-1, min(1, v.x / R))); uv.data[l.index].uv = ((x - min(xs)) / (max(xs) - min(xs)), (v.z - min(zs)) / (max(zs) - min(zs)))
        if sum(p.normal.y * p.area for p in o.data.polygons) > 0: o.data.flip_normals()
        q = tole_bombee(b, pts, R, y0 + .003, g=g, dent=.006, ep=.0); 
        if sum(p.normal.y * p.area for p in q.data.polygons) < 0: q.data.flip_normals()
        cx, cz = sum(xs) / len(xs), sum(zs) / len(zs)
        for x, z in pts: x, z = cx + (x - cx) * .86, cz + (z - cz) * .86; rivet((R * sin(x / R), y0 - R * cos(x / R) + R - .002, z), .0052, b, "-y")
        if dos: deplace(depuis(n0), (0, 0, 0), (0, 0, 180))
    tole(I[0], [(-.15, .245), (-.008, .235), (-.006, .455), (-.085, .47), (-.155, .4)], -.127, 1); tole(I[2], [(.0, .23), (.15, .25), (.158, .4), (.09, .465), (.004, .45)], -.124, 2); tole(I[3], [(-.145, .06), (.03, .05), (.034, .222), (-.15, .232)], -.122, 3); tole(I[1], [(.024, .045), (.148, .055), (.15, .235), (.02, .228)], -.1185, 4)
    tole(I[1], [(-.15, .22), (.15, .24), (.14, .45), (-.14, .455)], -.122, 6, True); tole(I[3], [(-.14, .04), (.145, .05), (.15, .225), (-.15, .21)], -.119, 7, True)
    for s_ in (-1, 1):
        nappe(lambda u, v: (s_ * (.095 + (v - .5) * .055), -.095 + .19 * u, .488 + .035 * sin(pi * u)), 14, 4, sg, .005); [nappe(lambda u, v, z=z: (s_ * (.162 + .024 * sin(pi * u)), -.085 + .17 * u, z + (v - .5) * .034), 12, 3, sg, .004) for z in (.1, .22)]; [boite((.007, .034, .042), (s_ * .19, 0, z), b, .0015) for z in (.1, .22)]
        n0 = len(PIECES); o = nappe(lambda u, v: ((u) * .12, (v - .5) * (.17 - .05 * u), -.055 * u * u + .006 * noise.noise(Vector((u * 3, v * 3, s_)))), 12, 12, I[0 if s_ < 0 else 3], .0); uv = o.data.uv_layers.new(name="img")
        for l in o.data.loops: v = o.data.vertices[l.vertex_index].co; uv.data[l.index].uv = (.5 + v.y / .17, v.x / .12)
        if sum(p.normal.z * p.area for p in o.data.polygons) < 0: o.data.flip_normals()
        nappe(lambda u, v: ((u) * .12, (.5 - v) * (.17 - .05 * u), -.003 - .055 * u * u + .006 * noise.noise(Vector((u * 3, 1 - v, s_)))), 12, 12, b, .0); [rivet((x, y, -.055 * (x / .12) ** 2 + .001), .005, b) for x in (.02, .1) for y in (-.055, .055)]; deplace(depuis(n0), (0, 0, 0), (0, 0, 0 if s_ > 0 else 180)); deplace(depuis(n0), (s_ * .125, 0, .475))
@modele(tex=1024, tris=6000)
def bh_metal_raffine():
    """lingots d'acier coulés, frappés d'un numéro, empilés et sanglés"""
    a = acier("acier", "8f9294", .34, rayon=.0025, usure=.5, sale=.5, rayures=.6, var=.5, rouille=.08); f = image("frappe", 256, 96, lambda d, w, h, P: (d.rounded_rectangle((8, 8, w - 8, h - 8), 10, outline="#4d5052", width=5), d.text((w / 2, h / 2), "FE 99", font=P(58), fill="#3d4042", anchor="mm")), fond="#85888a", metal=1, rug=.42, rayon=.002, usure=.3, sous=("b5b2aa", 1, .3), sale=.6); s = acier("feuillard", "4a4642", .5, rayon=.0015, rouille=.4)
    def lingot(c, r):
        n0 = len(PIECES); boite((.17, .07, .036), (0, 0, .018), a, .005, 3, effile=(.9, .76), bosse=.0012); nappe(lambda u, v: ((u - .5) * .12, (v - .5) * .034, .0362 - .0022 * (1 - (2 * u - 1) ** 6) * (1 - (2 * v - 1) ** 6)), 10, 6, a); decal(.062, .023, (0, 0, .0368), f, (0, 0, 0)); deplace(depuis(n0), c, (0, 0, r))
    for i, y in enumerate((-.076, 0, .076)): lingot((.003 * (i - 1), y, 0), (i - 1) * 1.5)
    for x in (-.044, .044): lingot((x * 1.0, .0, .0365), 90 + x * 40)
    lingot((.004, -.004, .073), 8)

if __name__ == "__main__":
    for nom in NOMS or TOUT:
        try:
            f, k = TOUT[nom]; neuf(); random.seed(nom); f(); o = ecrire(nom, P, **k); photo(o, nom, P, VUES)
        except Exception as e:
            import traceback; print("RATE", nom, repr(e)); traceback.print_exc()
