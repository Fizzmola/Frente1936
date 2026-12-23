"""Repaso de los edificios FBX de la galería sin abrir Unity ni Blender. Necesita numpy.

  python tools/galeria_fbx.py rendijas     cierra las cuñas entre hastial y teja y las juntas de 2 cm de las medianeras
  python tools/galeria_fbx.py colisiones   rehace colisiones_edificios.txt (el mismo cálculo que ColisionesGaleria.cs)
  python tools/galeria_fbx.py techos       rehace galeria_techos.json: qué parte de cada huella está bajo techo
  python tools/galeria_fbx.py verificar    compara los dos ficheros con los modelos sin escribir nada

'rendijas' solo mueve vértices de remate de muro: el resto del fichero queda byte a byte igual. Los .blend de origen
no se tocan, así que un modelo exportado de nuevo hay que volver a pasarlo; los ya pasados se reconocen por su huella
(tools/galeria_rendijas.json) y se saltan.
"""
import glob,hashlib,json,math,os,re,struct,sys,zlib
import numpy as np

RAIZ=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','game','Assets','Resources','Galeria')
HUELLAS=os.path.join(os.path.dirname(os.path.abspath(__file__)),'galeria_rendijas.json')
# Solo los modelos en los que se midió cielo entre el muro y la teja.
CON_RENDIJAS="""Calles_Molino_Ruinas__ayuntamiento_soportales Calles_Molino_Ruinas__molino_agua Casas__casa_aragonesa
Casas__casa_baja_corral Casas__casa_escalonada Casas__casa_esquina Casas__casa_estrecha_medianeras
Casas__casa_galeria_madera Casas__casa_labranza_L Casas__casa_pasadizo Casas__casa_plaza_balcon
Estacion_Socorro__casa_socorro Estacion_Socorro__estacion_rural Interiores_Paisaje__taller_carpinteria
Plaza_Era_Huerta__granero Plaza_Era_Huerta__iglesia_campanario Plaza_Era_Huerta__taberna""".split()

def leer(p):
    d=open(p,'rb').read();ver=struct.unpack_from('<I',d,23)[0];big=ver>=7500
    def prop(o):
        t=chr(d[o]);o+=1
        S={'Y':('<h',2),'C':('<b',1),'I':('<i',4),'F':('<f',4),'D':('<d',8),'L':('<q',8)}
        if t in S:f,n=S[t];return struct.unpack_from(f,d,o)[0],o+n
        if t in 'SR':n=struct.unpack_from('<I',d,o)[0];return d[o+4:o+4+n],o+4+n
        n,e,c=struct.unpack_from('<III',d,o);o+=12;b=d[o:o+c];b=zlib.decompress(b) if e else b
        return np.frombuffer(b,{'f':'<f4','d':'<f8','l':'<i8','i':'<i4','b':'i1'}[t]),o+c
    def nodo(o):
        if big:e,n,l=struct.unpack_from('<QQQ',d,o);o+=24
        else:e,n,l=struct.unpack_from('<III',d,o);o+=12
        k=d[o];o+=1
        if e==0:return None,o
        nm=d[o:o+k].decode();o+=k;ps=[]
        for _ in range(n):v,o=prop(o);ps.append(v)
        ch=[]
        while o<e:
            c,o=nodo(o)
            if c is None:break
            ch.append(c)
        return (nm,ps,ch),e
    o=27;r=[]
    while o<len(d):
        n,o=nodo(o)
        if n is None:break
        r.append(n)
    return r
def hijo(n,k):return next((c for c in n[2] if c[0]==k),None)
def P70(n):
    q=hijo(n,'Properties70');return {c[1][0].decode():c[1][4:] for c in q[2]} if q else {}
def rot(a):
    x,y,z=np.radians(a);cx,sx,cy,sy,cz,sz=np.cos(x),np.sin(x),np.cos(y),np.sin(y),np.cos(z),np.sin(z)
    return np.array([[cz,-sz,0],[sz,cz,0],[0,0,1]])@np.array([[cy,0,sy],[0,1,0],[-sy,0,cy]])@np.array([[1,0,0],[0,cx,-sx],[0,sx,cx]])
def modelo(p):
    """[(nombre, verts Nx3 en metros, x derecha, y norte/arriba del plano Blender, z arriba; caras list; material por cara)]"""
    r=leer(p);obj=next(n for n in r if n[0]=='Objects');con=next(n for n in r if n[0]=='Connections')
    gs=P70(next(n for n in r if n[0]=='GlobalSettings'));esc=gs['UnitScaleFactor'][0]/100
    geo={};mod={};mat={}
    for n in obj[2]:
        i=n[1][0]
        if n[0]=='Geometry':geo[i]=n
        if n[0]=='Model':mod[i]=n
        if n[0]=='Material':mat[i]=n
    par={};mats={};g2m={}
    for c in con[2]:
        a,b=c[1][1],c[1][2]
        if a in mod:par[a]=b
        if a in geo:g2m[a]=b
        if a in mat:mats.setdefault(b,[]).append(a)
    def loc(i):
        q=P70(mod[i]);T=np.eye(4)
        f=lambda k,z:np.array(q[k][:3],float) if k in q else np.array(z,float)
        T[:3,:3]=rot(f('PreRotation',(0,0,0)))@rot(f('Lcl Rotation',(0,0,0)))@np.diag(f('Lcl Scaling',(1,1,1)));T[:3,3]=f('Lcl Translation',(0,0,0));return T
    def glob(i):
        T=loc(i);j=par.get(i,0)
        while j in mod:T=loc(j)@T;j=par.get(j,0)
        return T
    out=[]
    for i,g in geo.items():
        m=g2m.get(i)
        if m not in mod:continue
        v=hijo(g,'Vertices')
        if v is None:continue
        v=np.asarray(v[1][0]).reshape(-1,3);T=glob(m);v=(v@T[:3,:3].T+T[:3,3])*esc
        v=np.c_[v[:,0],-v[:,2],v[:,1]] # FBX Y arriba -> plano (x, y norte, z arriba)
        ix=np.asarray(hijo(g,'PolygonVertexIndex')[1][0]);caras=[];c=[]
        for k in ix:
            if k<0:c.append(-k-1);caras.append(c);c=[]
            else:c.append(int(k))
        lm=hijo(g,'LayerElementMaterial');mi=np.zeros(len(caras),int)
        if lm is not None:
            a=np.asarray(hijo(lm,'Materials')[1][0]);mi=a if len(a)==len(caras) else np.full(len(caras),a[0])
        nm=[mat[k][1][1].split(b'\0')[0].decode('utf8','replace') for k in mats.get(m,[])] or ['?']
        out.append((mod[m][1][1].split(b'\0')[0].decode('utf8','replace'),v,caras,[nm[min(x,len(nm)-1)] for x in mi]))
    return out
TAM={'Y':2,'C':1,'I':4,'F':4,'D':8,'L':8}
def leer_crudo(d):
    big=struct.unpack_from('<I',d,23)[0]>=7500
    f,h=('<QQQ',24) if big else ('<III',12)
    def nodo(o):
        e,n,l=struct.unpack_from(f,d,o);k=d[o+h]
        if e==0:return None,o+h+1
        o+=h+1;nm=d[o:o+k];o+=k;ps=[]
        for _ in range(n):
            t=chr(d[o])
            if t in TAM:q=o+1+TAM[t]
            elif t in 'SR':q=o+5+struct.unpack_from('<I',d,o+1)[0]
            else:q=o+13+struct.unpack_from('<I',d,o+9)[0]
            ps.append(d[o:q]);o=q
        ch=None
        if o<e:
            ch=[]
            while True:
                c,o=nodo(o)
                if c is None:break
                ch.append(c)
        assert o==e,(nm,o,e);return [nm,ps,ch],e
    o=27;r=[]
    while True:
        c,o=nodo(o)
        if c is None:return r,d[:27],d[o:],big
        r.append(c)
def escribir(r,cab,pie,big):
    f,h=('<QQQ',24) if big else ('<III',12);out=bytearray(cab)
    def nodo(n):
        nm,ps,ch=n;a=len(out);out.extend(bytes(h));out.append(len(nm));out.extend(nm);b=len(out)
        for p in ps:out.extend(p)
        l=len(out)-b
        if ch is not None:
            for c in ch:nodo(c)
            out.extend(bytes(h+1))
        struct.pack_into(f,out,a,len(out),len(ps),l)
    for n in r:nodo(n)
    out.extend(bytes(h+1));out.extend(pie);return bytes(out)
def val(p):
    t=chr(p[0])
    if t in TAM:return struct.unpack('<'+{'Y':'h','C':'b','I':'i','F':'f','D':'d','L':'q'}[t],p[1:])[0]
    if t in 'SR':return p[5:]
    n,e,c=struct.unpack_from('<III',p,1);b=p[13:13+c];b=zlib.decompress(b) if e else b
    return np.frombuffer(b,{'f':'<f4','d':'<f8','l':'<i8','i':'<i4','b':'i1'}[t])
def simple(n):return (n[0].decode(),[val(p) for p in n[1]],[simple(c) for c in n[2] or []])
def alt(P,tri):
    """función: para puntos (x,y) alturas de corte con cada triángulo"""
    A=tri[:,0,:2];u=tri[:,1,:2]-A;v=tri[:,2,:2]-A;det=u[:,0]*v[:,1]-u[:,1]*v[:,0];ok=abs(det)>1e-9
    A,u,v,det,t=A[ok],u[ok],v[ok],det[ok],tri[ok]
    q=P-A;a=(q[:,0]*v[:,1]-q[:,1]*v[:,0])/det;b=(u[:,0]*q[:,1]-u[:,1]*q[:,0])/det
    m=(a>=-1e-6)&(b>=-1e-6)&(a+b<=1+1e-6);t=t[m];return t[:,0,2]+a[m]*(t[:,1,2]-t[:,0,2])+b[m]*(t[:,2,2]-t[:,0,2])
TEJ=re.compile('(?i)teja|cubierta')
NO=re.compile('(?i)madera|alero|esquinal|imposta|viga|forjado|suelo|cercha|interior|chimenea|reja|balcon|marquesina')
def comps(n,caras):
    pa=list(range(n))
    def r(x):
        while pa[x]!=x:pa[x]=pa[pa[x]];x=pa[x]
        return x
    for c in caras:
        for i in c[1:]:pa[r(i)]=r(c[0])
    return np.array([r(i) for i in range(n)])
def parchear(ruta,ver=False,hmax=.3):
    d=open(ruta,'rb').read();r,cab,pie,big=leer_crudo(d);assert escribir(r,cab,pie,big)==d,'no reproduce el original'
    s=[simple(n) for n in r];obj=next(i for i,n in enumerate(s) if n[0]=='Objects');con=next(n for n in s if n[0]=='Connections')
    esc=P70(next(n for n in s if n[0]=='GlobalSettings'))['UnitScaleFactor'][0]/100
    geo={};mod={}
    for i,n in enumerate(s[obj][2]):
        if n[0]=='Geometry':geo[n[1][0]]=(i,n)
        if n[0]=='Model':mod[n[1][0]]=n
    par={};g2m={}
    for c in con[2]:
        a,b=c[1][1],c[1][2]
        if a in mod:par[a]=b
        if a in geo:g2m[a]=b
    def loc(i):
        q=P70(mod[i]);T=np.eye(4);f=lambda k,z:np.array(q[k][:3] if k in q else z,float)
        T[:3,:3]=rot(f('PreRotation',(0,0,0)))@rot(f('Lcl Rotation',(0,0,0)))@np.diag(f('Lcl Scaling',(1,1,1)));T[:3,3]=f('Lcl Translation',(0,0,0));return T
    M=np.array([[1,0,0],[0,0,-1],[0,1,0]],float);ms=[]
    for i,(ix,g) in geo.items():
        if g2m.get(i) not in mod:continue
        T=loc(g2m[i]);j=par.get(g2m[i],0)
        while j in mod:T=loc(j)@T;j=par.get(j,0)
        R=M@T[:3,:3]*esc;t=M@T[:3,3]*esc;v=val(r[obj][2][ix][2][[c[0] for c in r[obj][2][ix][2]].index(b'Vertices')][1][0]).reshape(-1,3)
        caras=[];c=[]
        for k in hijo(g,'PolygonVertexIndex')[1][0]:
            if k<0:c.append(-k-1);caras.append(c);c=[]
            else:c.append(int(k))
        ms.append(dict(n=mod[g2m[i]][1][1].split(b'\0')[0].decode(),ix=ix,R=R,t=t,w=v@R.T+t,c=caras))
    tj=[]
    for m in ms:
        if TEJ.search(m['n']) and not re.search('(?i)hastial|alero_chim',m['n']):
            tj+= [m['w'][[c[0],c[k],c[k+1]]] for c in m['c'] for k in range(1,len(c)-1)]
        elif re.search('(?i)madera',m['n']):       # tablero bajo la teja
            for c in m['c']:
                q=m['w'][c];n=np.cross(q[1]-q[0],q[2]-q[0]);a=np.linalg.norm(n)/2
                if a>1 and .5<abs(n[2])/(2*a)<.995:tj+=[q[[0,k,k+1]] for k in range(1,len(c)-1)]
    if not tj:return None
    tj=np.array(tj);inf=[];sub=[]
    for m in ms:
        m['w0']=m['w'].copy();m['mx']=0
        if (TEJ.search(m['n']) or NO.search(m['n'])) and 'astial' not in m['n']:m['cp']=None;continue
        w=m['w'];m['cp']=cp=comps(len(w),m['c'])
        # medianeras y muros laterales 2 cm cortos: se alargan hasta tocar las fachadas
        if re.search('(?i)medianera|muro_(este|oeste)$',m['n']):
            for e,sg in((w[:,1].max(),1),(w[:,1].min(),-1)):w[abs(w[:,1]-e)<1e-3,1]+=sg*.025
        for k in np.unique(cp):
            q=np.nonzero(cp==k)[0];lo,hi=w[q].min(0),w[q].max(0);tam=hi-lo
            # solo lienzos de muro: largos y con altura; nunca canes, molduras ni tejas
            if hi[2]<1.8 or max(tam[:2])<1.5 or tam[2]<.2:continue
            t=np.array([w[[c[0],c[a],c[a+1]]] for c in m['c'] if cp[c[0]]==k for a in range(1,len(c)-1)]);cen=(lo+hi)/2
            for i in q:
                p=w[i]
                if p[2]<1.8:continue
                z=alt(p[:2],t)
                if len(z) and z.max()>p[2]+.02 and not (tam[2]<4 and p[2]<lo[2]+.02 and abs(p[1]-cen[1])>tam[1]/2-.03):continue
                p0=m['w0'][i][:2];pp=p0+np.clip(cen[:2]-p0,-.01,.01)      # 1 cm hacia dentro: no caer en el canto
                z=np.sort(alt(pp,tj));z=z[z>p[2]-.06]
                if not len(z) or z[0]-p[2]>hmax or z[0]<p[2]+.003:continue   # sin teja encima, o ya la toca
                n=min(z[0]+.015,(z[0]+(z[1] if len(z)>1 else z[0]+.04))/2)
                sub.append((id(m)*1000+k,p[0],p[1],p[2],n));m['mx']=max(m['mx'],n-p[2]);w[i,2]=n
    # el muro de debajo sube lo mismo que el remate que se apoya en el
    S=[]
    for k in {x[0] for x in sub}:
        q=np.array([x[1:] for x in sub if x[0]==k])
        for z in np.unique(q[:,2].round(2)):
            e=q[abs(q[:,2]-z)<.011];S.append((e[:,0].min()-.15,e[:,0].max()+.15,e[:,1].min()-.15,e[:,1].max()+.15,z,e[:,3].max()))
    S=np.array(S).reshape(-1,6)
    for m in ms:
        if m['cp'] is None or not len(S):continue
        w=m['w']
        for i in range(len(w)):
            p=w[i]
            if p[2]<1.8 or w[m['cp']==m['cp'][i],2].min()>p[2]-.3:continue
            q=S[(abs(S[:,4]-p[2])<.012)&(S[:,0]<p[0])&(p[0]<S[:,1])&(S[:,2]<p[1])&(p[1]<S[:,3])]
            if not len(q):continue
            z=alt(p[:2]+np.clip((w.min(0)+w.max(0))[:2]/2-p[:2],-.01,.01),tj);z=z[z>p[2]-.05]
            n=min(q[:,5].max(),z.min()+.015) if len(z) else q[:,5].max()
            if n>p[2]:m['mx']=max(m['mx'],n-p[2]);w[i,2]=n
    for m in ms:
        w=m['w'];nv=int((abs(w-m['w0'])>1e-9).any(1).sum())
        if nv:
            inf.append((m['n'],nv,round(float(m['mx']),3)));loc_=(w-m['t'])@np.linalg.inv(m['R']).T
            g=r[obj][2][m['ix']][2];vn=g[[c[0] for c in g].index(b'Vertices')];old=val(vn[1][0]).reshape(-1,3)
            keep=(np.abs(w-m['w0'])<1e-9).all(1);loc_[keep]=old[keep]
            b=zlib.compress(loc_.astype('<f8').tobytes(),1);vn[1][0]=b'd'+struct.pack('<III',loc_.size,1,len(b))+b
    return escribir(r,cab,pie,big),inf
CELDA=.25;CORTES=(.5,1.,1.5)
HERRAJE=.03                      # lo que sobresale de la hoja un herraje suyo: el margen con que la vista la quita
AJUSTE=.03                       # un canto se recorta a la obra si sobra más que esto
def g3(v):
    s=f"{float(np.float32(v)):.3f}".rstrip('0').rstrip('.');return '0' if s in('-0','') else s
def piezas(ruta,pre=None):
    for nm,v,caras,mt in modelo(ruta):
        if pre and not nm.startswith(pre):continue
        u=np.c_[-v[:,0],v[:,2],-v[:,1]]          # Unity: x, y arriba, z
        yield nm,u,[(c[0],c[i],c[i+1]) for c in caras for i in range(1,len(c)-1)]
def modelo_colisiones(clave,ruta,pre=None,suelo0=True,pilares=True):
    P=list(piezas(ruta,pre));V=np.concatenate([p[1] for p in P]);mn,mx=V.min(0),V.max(0);base=0. if suelo0 else mn[1]
    out=[];T=[];macizos=[]
    for nm,u,tri in P:
        n=nm.lower()
        if 'contencion' in n and np.ptp(u[:,1])>1.8:macizos.append((u.min(0),u.max(0)))   # terraplén: lleno por dentro
        hoja=any(s in n for s in('hoja','porton','portón','cancela','portillo'))
        if pilares and any(s in n for s in('pilar','marco')):hoja=False
        key={};idv=[key.setdefault(tuple(np.rint(p*1000).astype(int)),len(key)) for p in u];pa=list(range(len(key)))
        def r(x):
            while pa[x]!=x:pa[x]=pa[pa[x]];x=pa[x]
            return x
        for a,b,c in tri:
            a,b,c=r(idv[a]),r(idv[b]),r(idv[c]);pa[b]=a;pa[r(c)]=r(a)
        comp={}
        for a,b,c in tri:comp.setdefault(r(idv[a]),[]).append((a,b,c))
        # Una hoja con nombre propio, o sus herrajes, es una sola pieza aunque la malla venga en tablas sueltas.
        entera=not(pilares and any(q in n for q in('pilar','marco'))) and ('hoja' in n or 'herraje' in n) and u[:,1].min()-base<=.45 and np.ptp(u[:,1])>=1.2
        if entera:
            if 'hoja' in n:out.append('|'.join(['H',clave]+[g3(x) for x in (*u.min(0),*u.max(0))]))
            continue
        for t in comp.values():
            w=u[np.array(t)];lo,hi=w.min((0,1)),w.max((0,1));s=hi-lo;al,fi,an=s[1],min(s[0],s[2]),max(s[0],s[2]);bajo=lo[1]-base<=.45
            e=(1.6<=al<=2.7 and fi<=.3 and .6<=an<=1.8 and bajo) and not (pilares and any(q in n for q in('pilar','marco')))
            if hoja and bajo and al>=1.2:e=True
            if 'madera' in n and bajo and fi<=.12 and 2.5<=an<=3.1 and 2.3<=al<=2.9:e=True   # portón de pajar en un solo tablero
            if e:out.append('|'.join(['H',clave]+[g3(x) for x in (*lo,*hi)]))
            else:T.append(w)
    # El cerrojo y los clavos se van con su hoja: si no, quedan de poste invisible en mitad de la puerta.
    cajas=[np.array([float(v) for v in l.split('|')[2:]]).reshape(2,3) for l in out]
    T=[w for w in T if not any((w.min((0,1))>=q[0]-HERRAJE).all() and (w.max((0,1))<=q[1]+HERRAJE).all() for q in cajas)]
    T=np.concatenate(T);sz=mx-mn;x0,z0=mn[0]-CELDA,mn[2]-CELDA;nx,nz=math.ceil((sz[0]+.5)/CELDA-1e-6),math.ceil((sz[2]+.5)/CELDA-1e-6)
    m=[np.zeros((nz,nx),bool),np.zeros((nz,nx),bool)]
    B=np.full((nz,nx,4),np.inf);B[:,:,2:]=-np.inf       # lo que la obra ocupa de verdad en cada celda: x0, z0, x1, z1
    for k,co in enumerate(CORTES):
        y=base+co
        for w in T[(T[:,:,1].min(1)<=y)&(T[:,:,1].max(1)>=y)]:
            pts=[]
            for i in range(3):
                a,c=w[i],w[(i+1)%3]
                if (a[1]-y)*(c[1]-y)>0 or abs(a[1]-c[1])<1e-6:continue
                pts.append(a+(c-a)*((y-a[1])/(c[1]-a[1])))
            if len(pts)<2:continue
            p,q=pts[:2];n=max(1,math.ceil(math.hypot(p[0]-q[0],p[2]-q[2])/.05));s=np.linspace(0,1,n+1)[:,None];e=p+(q-p)*s
            cx=np.floor((e[:,0]-x0)/CELDA+1e-5).astype(int);cz=np.floor((e[:,2]-z0)/CELDA+1e-5).astype(int);ok=(cx>=0)&(cz>=0)&(cx<nx)&(cz<nz)
            m[0 if k else 1][cz[ok],cx[ok]]=True
            for j,f,v in((0,np.minimum,e[:,0]),(1,np.minimum,e[:,2]),(2,np.maximum,e[:,0]),(3,np.maximum,e[:,2])):f.at(B[:,:,j],(cz[ok],cx[ok]),v[ok])
    for lo,hi in macizos:
        a,b=[(int((q[0]-x0)/CELDA+1e-5),int((q[2]-z0)/CELDA+1e-5)) for q in(lo+.01,hi-.01)];m[0][a[1]:b[1]+1,a[0]:b[0]+1]=True
    m[1]&=~m[0];c=(mn+mx)/2;lleno=np.pad(m[0]|m[1],1)
    for alto,g in((1,m[0]),(0,m[1])):
        g=g.copy()
        for z in range(nz):
            for x in range(nx):
                if not g[z,x]:continue
                a=x
                while a+1<nx and g[z,a+1]:a+=1
                b=z
                while b+1<nz and g[b+1,x:a+1].all():b+=1
                g[z:b+1,x:a+1]=False
                # La celda redondea hacia fuera y se come las puertas: los cantos que dan a un hueco vuelven a la obra.
                r=[x0+x*CELDA,z0+z*CELDA,x0+(a+1)*CELDA,z0+(b+1)*CELDA];q=B[z:b+1,x:a+1]
                libre=(not lleno[z+1:b+2,x].any(),not lleno[z,x+1:a+2].any(),not lleno[z+1:b+2,a+2].any(),not lleno[b+2,x+1:a+2].any())
                for l in range(4):
                    v=q[:,:,l].min() if l<2 else q[:,:,l].max()
                    if libre[l] and np.isfinite(v) and abs(v-r[l])>AJUSTE:r[l]=v
                # Ni una lámina: la rejilla del núcleo necesita algo de grueso.
                for l in(0,1):
                    if r[l+2]-r[l]<.1:h=(r[l]+r[l+2])/2;r[l],r[l+2]=h-.05,h+.05
                out.append('|'.join(['P',clave,str(alto)]+[g3(v) for v in(r[0]-c[0],-(r[3]-c[2]),r[2]-c[0],-(r[1]-c[2]))]))
    return out

def sha(b):return hashlib.sha256(b).hexdigest()
def rendijas():
    h=json.load(open(HUELLAS)) if os.path.exists(HUELLAS) else {}
    for k in CON_RENDIJAS:
        f=os.path.join(RAIZ,'Edificios',k+'.fbx')
        if h.get(k)==sha(open(f,'rb').read()):print(k,'ya cerrado');continue
        b,inf=parchear(f);open(f,'wb').write(b);h[k]=sha(b);print(k,sum(x[1] for x in inf),'vértices, máximo',max(x[2] for x in inf),'m')
    open(HUELLAS,'w',newline='\n').write(json.dumps(h,indent=1,sort_keys=True)+'\n')
FBX=lambda:sorted(glob.glob(os.path.join(RAIZ,'Edificios','*.fbx')),key=os.path.basename)
def texto_colisiones():
    o=['# Generado por ColisionesGaleria.Generar: no editar a mano.']
    for f in FBX():o+=modelo_colisiones(os.path.basename(f)[:-4],f)
    return '\n'.join(o)+'\n'
def colisiones():
    t=texto_colisiones();open(os.path.join(RAIZ,'colisiones_edificios.txt'),'w',encoding='utf8',newline='\n').write(t);print(t.count('\n')-1,'líneas')

TECHOS=os.path.join(os.path.dirname(os.path.abspath(__file__)),'galeria_techos.json')
ALTURA_TECHO=1.9   # por debajo de esto no es techo: dinteles bajos, mesas y pretiles
SIN_TECHO=re.compile('(?i)parra|emparrad|arbol|planta_|cuerda|farol|reja|letrero|campana')
def techo(ruta):
    """Rectángulos bajo techo (metros del escenario respecto al centro del modelo, sin girar) y cotas de los pisos altos."""
    P=list(piezas(ruta));V=np.concatenate([p[1] for p in P]);mn,mx=V.min(0),V.max(0);c=(mn+mx)/2
    nx,nz=math.ceil((mx[0]-mn[0])/CELDA-1e-6),math.ceil((mx[2]-mn[2])/CELDA-1e-6)
    tri=[u[np.array(t)] for nm,u,t in P if len(t) and not SIN_TECHO.search(nm)]
    if not tri:return {'cubierto':0.,'pisos':[],'techos':[]}
    tri=np.concatenate(tri)[:,:,[0,2,1]]
    tri=tri[tri[:,:,2].max(1)>ALTURA_TECHO]
    n=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]);l=np.linalg.norm(n,axis=1);ok=l>1e-9;tri,n=tri[ok],n[ok]/l[ok,None]
    tri,n=tri[abs(n[:,2])>.3],n[abs(n[:,2])>.3]   # ni muros ni cantos
    lo,hi=tri[:,:,:2].min(1),tri[:,:,:2].max(1);g=np.zeros((nz,nx),bool);suelos=[]
    for z in range(nz):
        pz=mn[2]+(z+.5)*CELDA;fila=(lo[:,1]<=pz)&(hi[:,1]>=pz)
        for x in range(nx):
            px=mn[0]+(x+.5)*CELDA;m=fila&(lo[:,0]<=px)&(hi[:,0]>=px)
            if not m.any():continue
            h=alt(np.array([px,pz]),tri[m]);h=h[h>ALTURA_TECHO];g[z,x]=len(h)>0
            llano=alt(np.array([px,pz]),tri[m&(abs(n[:,2])>.99)])
            # Un piso: cara llana con algo más de 1,8 m por encima (si no, es cubierta o tablero bajo la teja).
            for a in {round(float(q)*10)/10 for q in llano if q>2.2 and len(h) and h.max()>q+1.8 and not ((h>q+.05)&(h<q+.5)).any()}:suelos.append(a)
    # Fuera tiras de menos de 0,75 m: aleros sobre el patio y coronaciones de tapia.
    q=np.pad(g,1);e=np.ones_like(g)
    for i in range(3):
        for j in range(3):e&=q[i:i+nz,j:j+nx]
    q=np.pad(e,1);g=np.zeros_like(g)
    for i in range(3):
        for j in range(3):g|=q[i:i+nz,j:j+nx]
    total=g.sum();pisos=[]
    for a in sorted(set(suelos)):
        k=sum(abs(b-a)<.11 for b in suelos)
        if total and k>.3*total and (not pisos or a-pisos[-1]>1.8):pisos.append(a)
    r=[];g=g.copy()
    for z in range(nz):
        for x in range(nx):
            if not g[z,x]:continue
            a=x
            while a+1<nx and g[z,a+1]:a+=1
            b=z
            while b+1<nz and g[b+1,x:a+1].all():b+=1
            g[z:b+1,x:a+1]=False
            r.append([round(float(v),2) for v in (mn[0]+x*CELDA-c[0],-(mn[2]+(b+1)*CELDA-c[2]),mn[0]+(a+1)*CELDA-c[0],-(mn[2]+z*CELDA-c[2]))])
    return {'cubierto':round(float(total)/(nx*nz),2),'pisos':pisos,'techos':r}
def texto_techos():
    con=set(l.split('|')[1] for l in open(os.path.join(RAIZ,'colisiones_edificios.txt'),encoding='utf8') if l[0]=='P')
    d={os.path.basename(f)[:-4]:techo(f) for f in FBX() if os.path.basename(f)[:-4] in con}
    return '{\n'+',\n'.join('%s: %s'%(json.dumps(k),json.dumps(v)) for k,v in d.items())+'\n}\n'
def techos():
    t=texto_techos();open(TECHOS,'w',encoding='utf8',newline='\n').write(t)
    for k,v in json.loads(t).items():print('%-55s %3d %% cubierto · pisos %s · %d rectángulos'%(k,v['cubierto']*100,v['pisos'],len(v['techos'])))
def verificar():
    mal=0
    for ruta,nuevo in((os.path.join(RAIZ,'colisiones_edificios.txt'),texto_colisiones()),(TECHOS,texto_techos())):
        viejo=open(ruta,encoding='utf8').read();a,b=viejo.splitlines(),nuevo.splitlines()
        dif=set(a)^set(b);mal+=len(dif)>0
        print(os.path.basename(ruta),'coincide con los modelos' if not dif else 'NO coincide: %d líneas, p. ej. %s'%(len(dif),sorted(dif)[0][:160]))
    sys.exit(1 if mal else 0)
if __name__=='__main__':
    {'rendijas':rendijas,'colisiones':colisiones,'techos':techos,'verificar':verificar}[sys.argv[1]]()
