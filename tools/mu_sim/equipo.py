# "python equipo.py" (desde tools/mu_sim): equipo que tiene un jugador gratis en cada reset, sacado de la simulacion.
import sys, collections, statistics as st, time
sys.path.insert(0, '.')
sys.stdout.reconfigure(encoding='utf-8')
exec(open('run.py', encoding='utf-8').read().split('def correr')[0].replace('__file__', "'run.py'"))
from sim.mundo import Mundo
puntos = [(0,50),(0,100),(0,150),(0,200),(0,250),(0,300),(0,350),(0,400),(1,200),(2,200),(3,200),(5,200),(8,278),(10,200),(15,200),(20,200),(30,200),(40,200),(50,200),(70,200),(90,200),(110,200),(132,400)]
fotos = collections.defaultdict(list)
vistos = set()
original = Mundo.cazar
def cazar(self, j, minutos, *a):
    while minutos > 0:  # de a 10 minutos, para ver los niveles del primer reset
        paso = min(10, minutos)
        minutos -= paso
        original(self, j, paso, *a)
        foto(self, j)

def foto(self, j):
    if j.vip_pagado != 'gratis': return
    ahora = j.resets * 400 + j.nivel(self.prog)
    for r, n in puntos:
        if (self.semilla_foto, j.id, r, n) not in vistos and ahora >= r*400+n and j.grand == 0:
            vistos.add((self.semilla_foto, j.id, r, n))
            fotos[(r,n)].append(([None if p is None else (p.escalon, p.nivel, p.excelente, p.suerte) for p in j.inv.piezas], j.inv.alas, j.horas_jugadas, ahora-(r*400+n)))
Mundo.cazar = cazar
for semilla in (1,2,3):
    t=time.time()
    config = cargar({})
    m = Mundo(config, semilla); m.semilla_foto = semilla; m.simular()
    print('semilla', semilla, f'{time.time()-t:.0f} s', file=sys.stderr)
for r, n in puntos:
    f = fotos[(r,n)]
    if not f: print(r, n, 'sin datos'); continue
    med = lambda xs: st.median(xs) if xs else 0
    con = med([sum(p is not None for p in x[0]) for x in f])
    escal = med([p[0] for x in f for p in x[0] if p] or [0])
    niv = med([p[1] for x in f for p in x[0] if p] or [0])
    exc = st.mean([sum(1 for p in x[0] if p and p[2]) for x in f])
    alas = collections.Counter(x[1] for x in f).most_common(1)[0][0]
    cuartil = sorted(st.mean([p[1] if p else 0 for p in x[0]]) for x in f)
    print(f'{r};{n};muestras={len(f)};piezas={con};escalon={escal};nivel=+{niv};nivel_q25={cuartil[len(cuartil)//4]:.1f};q75={cuartil[3*len(cuartil)//4]:.1f};excelentes={exc:.1f};alas={alas};horas={med([x[2] for x in f]):.0f};salto={med([x[3] for x in f]):.0f}')
