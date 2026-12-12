"""Lectura/OBB independientes de Unity. Nunca escribe la escena ni requiere paquetes.

python Tools/Comprobar-GeometriaMamparas.py
"""
from pathlib import Path
import math
import re

ROOT = Path(__file__).resolve().parents[1]


def vec(text, key, default=(0., 0., 0.)):
    match = re.search(r"^  " + re.escape(key) + r": \{([^}]+)\}", text, re.M)
    return tuple(float(v.split(":")[1]) for v in match[1].split(",")) if match else default


def ref(text, key):
    match = re.search(r"^  " + re.escape(key) + r": \{fileID: (-?\d+)", text, re.M)
    return int(match[1]) if match else 0


def add(a, b): return tuple(x + y for x, y in zip(a, b))
def sub(a, b): return tuple(x - y for x, y in zip(a, b))
def mul(a, k): return tuple(x * k for x in a)
def dot(a, b): return sum(x * y for x, y in zip(a, b))
def cross(a, b): return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])


def rotation(q):
    x, y, z, w = q
    return ((1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)),
            (2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)),
            (2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)))


def transform(matrix, p):
    return tuple(dot(row[:3], p) + row[3] for row in matrix[:3])


def multiply(a, b):
    return tuple(tuple(sum(a[i][k]*b[k][j] for k in range(4)) for j in range(4)) for i in range(4))


class Box:
    def __init__(self, name, center, axes, half):
        self.name, self.center, self.axes, self.half = name, center, axes, half

    @classmethod
    def yaw(cls, name, center, size, angle=0):
        a = math.radians(angle)
        return cls(name, center, ((math.cos(a), 0, -math.sin(a)), (0, 1, 0), (math.sin(a), 0, math.cos(a))), mul(size, .5))

    def penetration(self, other):
        distance = sub(other.center, self.center)
        result = math.inf
        for raw in (*self.axes, *other.axes, *(cross(a,b) for a in self.axes for b in other.axes)):
            length = math.sqrt(dot(raw, raw))
            if length < 1e-8: continue
            axis = mul(raw, 1/length)
            r1 = sum(h*abs(dot(a, axis)) for a,h in zip(self.axes, self.half))
            r2 = sum(h*abs(dot(a, axis)) for a,h in zip(other.axes, other.half))
            overlap = r1 + r2 - abs(dot(distance, axis))
            if overlap <= 1e-7: return 0.
            result = min(result, overlap)
        return result


def scene_boxes():
    text = (ROOT / "Assets/Scenes/FICCT236.unity").read_text(encoding="utf-8-sig")
    docs = {int(i): (int(kind), data) for kind,i,data in re.findall(r"^--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=^--- !u!|\Z)", text, re.M | re.S)}
    objects, transforms, game_transforms = {}, {}, {}
    for i, (kind, data) in docs.items():
        if kind == 1:
            name = re.search(r"^  m_Name: (.*)$", data, re.M)
            if name: objects[i] = name[1].strip('"')
        if kind in (4, 224) and "m_LocalPosition:" in data:
            transforms[i] = data
            game_transforms[ref(data, "m_GameObject")] = i
    identity = ((1,0,0,0), (0,1,0,0), (0,0,1,0), (0,0,0,1))
    matrices, paths = {0: identity}, {0: ""}

    def world(i):
        if i in matrices: return matrices[i]
        data = transforms[i]
        parent = ref(data, "m_Father")
        r, p, s = rotation(vec(data, "m_LocalRotation", (0,0,0,1))), vec(data, "m_LocalPosition"), vec(data, "m_LocalScale", (1,1,1))
        local = tuple(tuple(r[row][col]*s[col] for col in range(3)) + (p[row],) for row in range(3)) + ((0,0,0,1),)
        matrices[i] = multiply(world(parent), local)
        paths[i] = paths[parent] + "/" + objects.get(ref(data, "m_GameObject"), "?")
        return matrices[i]

    result = []
    for i, (kind, data) in docs.items():
        if kind != 65 or re.search(r"^  m_Enabled: 0$", data, re.M): continue
        tid = game_transforms.get(ref(data, "m_GameObject"))
        if tid is None: continue
        m = world(tid)
        columns = [tuple(m[row][col] for row in range(3)) for col in range(3)]
        lengths = [math.sqrt(dot(v,v)) for v in columns]
        axes = tuple(mul(v, 1/length) for v,length in zip(columns,lengths))
        result.append(Box(paths[tid], transform(m, vec(data, "m_Center")), axes, tuple(s*l/2 for s,l in zip(vec(data, "m_Size", (1,1,1)), lengths))))

    # La puerta original es una instancia de prefab: omitirla ocultaba precisamente el choque real.
    prefab = (ROOT / "Assets/FICCTGenerado/Prefabs/PuertaMadera.prefab").read_text(encoding="utf-8-sig")
    guid = re.search(r"guid: (\w+)", (ROOT / "Assets/FICCTGenerado/Prefabs/PuertaMadera.prefab.meta").read_text())[1]
    pd = {int(i): (int(k),d) for k,i,d in re.findall(r"^--- !u!(\d+) &(-?\d+)\n(.*?)(?=^--- !u!|\Z)", prefab, re.M | re.S)}
    root_tid, root_data = next((i,d) for i,(k,d) in pd.items() if k == 4 and ref(d,"m_Father") == 0)
    root_gid = ref(root_data, "m_GameObject")
    collider_data = next(d for k,d in pd.values() if k == 65 and ref(d,"m_GameObject") == root_gid)
    for _, (kind,data) in docs.items():
        if kind != 1001 or not re.search(r"m_SourcePrefab: \{fileID: \d+, guid: " + guid, data): continue
        parent = int(re.search(r"m_TransformParent: \{fileID: (\d+)", data)[1])
        p, q, s = list(vec(root_data,"m_LocalPosition")), list(vec(root_data,"m_LocalRotation",(0,0,0,1))), list(vec(root_data,"m_LocalScale",(1,1,1)))
        name = "PuertaMadera"
        for target, key, value in re.findall(r"- target: \{fileID: (\d+),[^\n]+\n      propertyPath: ([^\n]+)\n      value: ([^\n]*)", data):
            if key == "m_Name": name = value
            if int(target) != root_tid: continue
            for prefix, values, labels in (("m_LocalPosition.",p,"xyz"),("m_LocalRotation.",q,"xyzw"),("m_LocalScale.",s,"xyz")):
                if key.startswith(prefix): values[labels.index(key[-1])] = float(value)
        r = rotation(q)
        local = tuple(tuple(r[row][col]*s[col] for col in range(3))+(p[row],) for row in range(3))+((0,0,0,1),)
        m = multiply(world(parent),local)
        columns = [tuple(m[row][col] for row in range(3)) for col in range(3)]
        lengths = [math.sqrt(dot(v,v)) for v in columns]
        result.append(Box(paths[parent]+"/"+name+"/BoxCollider(prefab)", transform(m,vec(collider_data,"m_Center")),
                          tuple(mul(v,1/l) for v,l in zip(columns,lengths)), tuple(a*l/2 for a,l in zip(vec(collider_data,"m_Size"),lengths))))
    return result, objects


def door_geometry(width, angle, state, origin):
    inner, outer = .12, .12+2*width+.04
    leaves = []
    for i, x in enumerate((-outer,-inner,inner,outer)):
        sign = 1 if i%2 == 0 else -1
        opened = state == 3 or (state == 1 and i < 2) or (state == 2 and i >= 2)
        yaw = sign*angle if opened else 0
        a = math.radians(yaw)
        def center(p):
            return add(origin,(x+math.cos(a)*p[0]+math.sin(a)*p[2], .02+p[1], -math.sin(a)*p[0]+math.cos(a)*p[2]))
        leaves.append([Box.yaw(f"Puerta{i+1}/Collider",center((sign*width/2,2.15/2,0)),(width,2.15,.06),yaw),
                       Box.yaw(f"Puerta{i+1}/Manija",center((sign*(width-.12),1.1,-.0525)),(.025,.35,.065),yaw)])
    return leaves


def new_fixed(width, origin):
    s = .08+2*width+.12+.06
    fixed = [Box.yaw("MarcoCentral",add(origin,(0,1.6,0)),(.16,3.2,.1))]
    fixed += [Box.yaw("PosteExterior",add(origin,(x,1.6,0)),(.06,3.2,.09)) for x in (-s+.03,s-.03)]
    fixed += [Box.yaw("Travesano",add(origin,(0,2.21,0)),(2*s,.06,.09))]
    # Retornos locales de la solución: apartar también la manija de la puerta del aula.
    a=(-s-.1,0,0); b=(-1.6-origin[0],0,2-origin[2]); elbow=(-1.7-origin[0],0,1.65-origin[2])
    segments=[(a,elbow),(elbow,b),((s+.1,0,0),(1.6-origin[0],0,2-origin[2]))]
    for a,b in segments:
        d=sub(b,a)
        fixed.append(Box.yaw("Retorno", add(origin,add(mul(add(a,b),.5),(0,1.6,0))),(.2,3.2,math.sqrt(dot(d,d))),math.degrees(math.atan2(d[0],d[2]))))
    return fixed


def free_width(width, origin, par, leaves, fixed):
    s = .08+2*width+.12+.06
    left,right = (-s+.06,-.08) if par == 0 else (.08,s-.06)
    z_min, z_max = -width-.12,.3
    obstacles = [*fixed,*(b for pair in leaves for b in pair)]
    def free(x):
        probe = Box.yaw("Sonda",add(origin,(x,.05+1.83/2,(z_min+z_max)/2)),(.002,1.83,z_max-z_min))
        return all(probe.penetration(b) <= .0005 for b in obstacles)
    count = math.ceil((right-left)/.02)
    best = (left,left); start = left; previous = left; was_free = False
    def boundary(a,b,towards_free):
        for _ in range(10):
            m=(a+b)/2
            if free(m) == towards_free: b=m
            else: a=m
        return b if towards_free else a
    for i in range(count+1):
        x=left+(right-left)*i/count
        current=free(x)
        if current and not was_free: start=x if i==0 else boundary(previous,x,True)
        if was_free and (not current or i==count):
            end=x if current else boundary(previous,x,False)
            if end-start > best[1]-best[0]: best=(start,end)
        previous,was_free=x,current
    return max(0,best[1]-best[0]-.001)


def main():
    boxes, objects = scene_boxes()
    region = Box.yaw("region", (0, 4.55, 1.25), (5, 2.24, 2.6))
    near = [b for b in boxes if b.penetration(region) > 0]
    print("Colliders persistidos cerca de la mampara del piso 1:")
    for b in near:
        print(b.name, "centro=", b.center, "semiejes=", b.half)
    residuals = [n for n in objects.values() if n.startswith(("BotoneraCentral_", "ZonaAscensoresCorregida", "MamparaAccesoPasillo"))]
    print("Residuos reconocibles en escena GUARDADA:", residuals)

    # Si la corrección ya fue guardada, no comparar las hojas hipotéticas con
    # otra copia de esa misma mampara. Conservar todos los obstáculos ajenos.
    near = [b for b in near if "/MamparaAccesoPasillo/" not in b.name]

    # Regresión con el obstáculo REAL leído de la instancia de prefab guardada, no sólo cuatro rectángulos aislados.
    wood = next(b for b in near if "/Aula_11/Puerta/HojaAbierta_180/" in b.name)
    old_leaves=door_geometry(.85,90,0,(0,3.5,1.4))
    penetration=old_leaves[0][0].penetration(wood)
    assert penetration > .001, "No se reprodujo el error original"
    print(f"Regresión A/C: Puerta1 contra {wood.name}: penetración SAT {penetration:.4f} m")
    old_open=door_geometry(.85,90,1,(0,3.5,1.4))
    old_width=free_width(.85,(0,3.5,1.4),0,old_open,[*near,*new_fixed(.85,(0,3.5,1.4))[:4]])
    assert old_width < 1.3
    print(f"Regresión paso antiguo: {old_width:.3f} m (<1.300)")
    for floor in range(1,5):
        original=next(b for b in boxes if f"/Piso_{floor}/Aula_{floor}1/Puerta/HojaAbierta_180/" in b.name)
        depth=door_geometry(.85,90,0,(0,floor*3.5,1.4))[0][0].penetration(original)
        assert abs(depth-.16)<.0001,(floor,depth)
        print(f"Regresión piso {floor}: mismo obstáculo real, penetración {depth:.4f} m")

    # Leer las constantes del generador para detectar discrepancias accidentales en esta prueba.
    generator=(ROOT/"Assets/Editor/FICCT/GeneradorMamparas.cs").read_text(encoding="utf-8")
    z=float(re.search(r"CentroZ = ([\d.]+)f",generator)[1])
    assert z==.65 and "1.65f - CentroZ" in generator
    widths={}
    checks=0
    for width in (.8,.85,.9):
        for angle in (85,90):
            origin=(max(0,.08+2*width+.12+.06-1.5-.06),3.5,z)
            fixed=[*near,*new_fixed(width,origin)]
            # También mantener el retorno apartado de la manija visible de madera (sin collider en el original).
            handle=Box.yaw("ManijaOriginalAula11",(-1.495,4.52,1.45),(.08,.04,.15),180)
            assert all(b.penetration(handle)<=.0005 for b in new_fixed(width,origin) if b.name=="Retorno")
            for state in range(4):
                leaves=door_geometry(width,angle,state,origin)
                for i,pair in enumerate(leaves):
                    for moving in pair:
                        for other in [*fixed,*(b for later in leaves[i+1:] for b in later)]:
                            checks+=1
                            assert moving.penetration(other) <= .0005,(width,angle,state,moving.name,other.name,moving.penetration(other))
                for par in range(2):
                    opened=state==3 or (state==1 and par==0) or (state==2 and par==1)
                    if not opened: continue
                    measured=free_width(width,origin,par,leaves,fixed)
                    assert measured >= 1.3,(width,angle,state,par,measured)
                    widths[(width,angle,par)]=measured
    print(f"Nuevas poses: {checks} pares de colliders OBB sin penetraciones; 24 estados A-D con anchos/ángulos extremos.")
    for key,value in sorted(widths.items()): print(f"Hoja {key[0]:.2f}, apertura {key[1]}°, par {key[2]+1}: ancho conservador {value:.3f} m")
    print("Prueba independiente: NO ejecuta Unity, PhysX ni Undo. La escena permanece intacta.")


if __name__ == "__main__": main()
