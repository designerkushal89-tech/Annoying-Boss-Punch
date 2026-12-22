"""Builds a cartoon boxing glove (Unity axes: +Z = punch direction, +Y up, +X right; right hand, palm down).
Writes BoxingGlove.obj/.mtl with two materials: GloveMain (recoloured by skins) and GloveBand (white stripe).
Unity's OBJ importer mirrors X, so X is negated on export; triangles are wound clockwise (Unity front face)."""
import numpy as np, sys

parts = {"GloveMain": [], "GloveBand": []}   # lists of (verts, tris)

def smooth(t):
    t = np.clip(t, 0, 1); return t * t * (3 - 2 * t)

def grid_surface(fn, nu, nv, wrap_u=True, cap_v=True):
    """fn(u in [0,1), v in [0,1]) -> point. v=0 and v=1 are poles when cap_v."""
    us = np.arange(nu) / nu if wrap_u else np.linspace(0, 1, nu)
    vs = np.linspace(0, 1, nv)
    V = []
    for v in vs[1:-1] if cap_v else vs:
        for u in us:
            V.append(fn(u, v))
    rows = nv - 2 if cap_v else nv
    T = []
    def idx(r, c): return r * nu + (c % nu)
    for r in range(rows - 1):
        for c in range(nu if wrap_u else nu - 1):
            a, b, d, e = idx(r, c), idx(r, c + 1), idx(r + 1, c), idx(r + 1, c + 1)
            T += [(a, d, b), (b, d, e)]
    if cap_v:
        p0 = len(V); V.append(fn(0, 0.0))
        p1 = len(V); V.append(fn(0, 1.0))
        for c in range(nu):
            T.append((p0, idx(0, c), idx(0, c + 1)))
            T.append((p1, idx(rows - 1, c + 1), idx(rows - 1, c)))
    return np.array(V, float), np.array(T, int)

def fix_winding(V, T, center):
    """Make every triangle face outward from `center` (approximate convex-ish parts)."""
    out = []
    for a, b, c in T:
        n = np.cross(V[b] - V[a], V[c] - V[a])
        mid = (V[a] + V[b] + V[c]) / 3
        # Unity front face = clockwise seen from outside => cross(b-a, c-a) points INWARD in left-handed math;
        # we build in plain right-handed math then the X mirror on export flips it, so make normals outward here.
        out.append((a, b, c) if np.dot(n, mid - center) >= 0 else (a, c, b))
    return np.array(out)

def spe(t, e):  # signed power
    return np.sign(t) * np.abs(t) ** e

# ---- fist body: rounded superellipsoid, knuckles fuller at the front and top
def body(u, v):
    th = 2 * np.pi * u; ph = np.pi * v - np.pi / 2           # v: back(-Z) .. front(+Z)
    cx, cy = np.cos(th), np.sin(th)
    z = spe(np.sin(ph), 0.75)
    r = spe(np.cos(ph), 0.75)
    x, y = spe(cx, 0.8) * r, spe(cy, 0.8) * r
    front = smooth((z + 0.2) / 1.2)
    rx = 0.205 + 0.025 * front
    ry = 0.165 + 0.035 * front * (y > 0)                      # knuckle hump on top
    rz = 0.215
    p = np.array([x * rx, y * ry - 0.01, z * rz + 0.06])
    # curl the front down a little, like a closed fist
    p[1] -= 0.05 * smooth((p[2] - 0.05) / 0.2) * (1 - 0.5 * (y > 0))
    return p
V, T = grid_surface(body, 48, 40)
parts["GloveMain"].append((V, fix_winding(V, T, np.array([0, -0.01, 0.06]))))

# ---- thumb: ellipsoid along the inner (left, -X) side, lying forward
def thumb(u, v):
    th = 2 * np.pi * u; ph = np.pi * v - np.pi / 2
    x, y, z = np.cos(ph) * np.cos(th), np.cos(ph) * np.sin(th), np.sin(ph)
    p = np.array([x * 0.075, y * 0.085, z * 0.15])
    a = np.radians(-18)                                        # tilt tip inward toward the fist
    rot = np.array([[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]])
    return rot @ p + np.array([-0.175, 0.04, 0.03])
V, T = grid_surface(thumb, 28, 22)
parts["GloveMain"].append((V, fix_winding(V, T, np.array([-0.175, 0.04, 0.03]))))

# ---- cuff: rounded tube from z=-0.34 to -0.08, closed at the back with a slight dome
def cuff(u, v):
    th = 2 * np.pi * u
    z0, z1 = -0.36, -0.06
    if v < 0.12:                                               # back cap (dome)
        k = v / 0.12; r = np.sin(k * np.pi / 2); z = z0 - 0.02 * np.cos(k * np.pi / 2)
    else:
        k = (v - 0.12) / 0.88; r = 1.0 + 0.04 * np.sin(k * np.pi); z = z0 + (z1 - z0) * k
    flare = 1.0 + 0.10 * smooth((z - (z1 - 0.08)) / 0.08)      # widens into the fist
    return np.array([np.cos(th) * 0.145 * r * flare, np.sin(th) * 0.135 * r * flare - 0.01, z])
V, T = grid_surface(cuff, 40, 26, cap_v=False)
# close front end (hidden inside the fist) with a fan so the mesh is watertight
c = len(V); V = np.vstack([V, [0, -0.01, -0.06]]); nu = 40; last = (26 - 1) * nu
T = np.vstack([T, [(c, last + i, last + (i + 1) % nu) for i in range(nu)]])
parts["GloveMain"].append((V, fix_winding(V, T, np.array([0, -0.01, -0.21]))))

# ---- white band: thin ring proud of the cuff
def band(u, v):
    th = 2 * np.pi * u; z = -0.255 + 0.055 * v
    bulge = 1.0 + 0.045 * np.sin(v * np.pi) + 0.012
    return np.array([np.cos(th) * 0.145 * 1.04 * bulge, np.sin(th) * 0.135 * 1.04 * bulge - 0.01, z])
V, T = grid_surface(band, 40, 6, cap_v=False)
parts["GloveBand"].append((V, fix_winding(V, T, np.array([0, -0.01, -0.23]))))

def vertex_normals(V, T):
    N = np.zeros_like(V)
    for a, b, c in T:
        n = np.cross(V[b] - V[a], V[c] - V[a]); N[a] += n; N[b] += n; N[c] += n
    return N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)

def export(path):
    lines = ["# Boxing glove for Annoying Boss Punch. Generated by make_glove.py, original work, CC0.",
             "mtllib BoxingGlove.mtl", "o BoxingGlove"]
    off = 1; faces = []
    for mat, plist in parts.items():
        faces.append("usemtl " + mat)
        for V, T in plist:
            N = vertex_normals(V, T)
            for p in V: lines.append("v %.5f %.5f %.5f" % (-p[0], p[1], p[2]))
            for n in N: lines.append("vn %.5f %.5f %.5f" % (-n[0], n[1], n[2]))
            # X is mirrored above, which flips handedness: swap b and c so faces stay outward-facing (CCW) in the file
            for a, b, c in T: faces.append("f %d//%d %d//%d %d//%d" % (a+off, a+off, c+off, c+off, b+off, b+off))
            off += len(V)
    open(path + ".obj", "w").write("\n".join(lines + faces) + "\n")
    open(path + ".mtl", "w").write("newmtl GloveMain\nKd 0.88 0.06 0.06\n\nnewmtl GloveBand\nKd 0.97 0.97 0.97\n")

def render(path):
    import matplotlib; matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    from mpl_toolkits.mplot3d.art3d import Poly3DCollection
    fig = plt.figure(figsize=(12, 4), dpi=110)
    views = [(15, -60, "back-left (player view)"), (20, 30, "front-right"), (88, -90, "top")]
    light = np.array([0.4, 0.8, -0.5]); light /= np.linalg.norm(light)
    for i, (el, az, title) in enumerate(views):
        ax = fig.add_subplot(1, 3, i + 1, projection="3d")
        for mat, plist in parts.items():
            base = np.array([0.88, 0.1, 0.1]) if mat == "GloveMain" else np.array([0.97, 0.97, 0.97])
            for V, T in plist:
                tris = V[T][:, :, [0, 2, 1]]                 # plot (x, z, y) so Y is up
                n = np.cross(V[T][:, 1] - V[T][:, 0], V[T][:, 2] - V[T][:, 0])
                n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
                shade = 0.45 + 0.55 * np.clip(n @ light, 0, 1)
                pc = Poly3DCollection(tris, facecolors=np.clip(base[None] * shade[:, None], 0, 1), linewidths=0)
                ax.add_collection3d(pc)
        ax.set_xlim(-0.3, 0.3); ax.set_ylim(-0.4, 0.3); ax.set_zlim(-0.3, 0.3)
        ax.set_box_aspect((0.6, 0.7, 0.6)); ax.view_init(el, az); ax.set_title(title); ax.axis("off")
    plt.tight_layout(); plt.savefig(path)

if __name__ == "__main__":
    out = sys.argv[1]
    export(out + "/BoxingGlove"); render(out + "/glove_preview.png")
    tot = sum(len(T) for pl in parts.values() for _, T in pl)
    print("triangles", tot)
