"""Separate glove, weapon and cape influences on the three scanned fighters."""
import numpy as np
from scipy.sparse import coo_matrix, csgraph
def smooth(lo, hi, value):
    t = np.clip((value-lo)/(hi-lo), 0, 1)
    return t*t*(3-2*t)


def cut(points, faces, score, active):
    """Separate fused surfaces by minimum cut on welded mesh edges.
    The prior is a signed distance to an approximate anatomical boundary.
    A short neck in the surface costs less to cut than a broad sheet.
    """
    zone = active & (np.abs(score) < .034)
    mapping = np.full(len(points), -1, dtype=int)
    n = zone.sum()
    mapping[zone] = np.arange(n)
    mapping[~zone] = n + (score[~zone] < 0).astype(int)
    a, b = faces.ravel(), faces[:, [1, 2, 0]].ravel()
    good = zone[a] | zone[b]
    a, b = a[good], b[good]
    length = np.linalg.norm(points[a] - points[b], axis=1)
    cost = np.clip(5000*length, 5, 38).astype(int)
    u, v = mapping[a], mapping[b]
    seeds = mapping[zone]
    terminal = n + (score[zone] < 0).astype(int)
    strength = np.rint(7*(np.abs(score[zone])/.034)**2).astype(int)
    graph = coo_matrix((np.r_[cost, cost, strength, strength],
                        (np.r_[u, v, seeds, terminal], np.r_[v, u, terminal, seeds])),
                       shape=(n+2, n+2)).tocsr()
    residual = graph - csgraph.maximum_flow(graph, n, n+1).flow
    residual.eliminate_zeros()
    near = csgraph.breadth_first_order(residual, n, return_predecessors=False)
    result = score > 0
    result[zone] = False
    result[np.flatnonzero(zone)[near[near < n]]] = True
    return result


def regions(p, faces, role):
    # Cohere vertices separated by UV seams without modifying UVs or normals.
    v, weld = np.unique(p, axis=0, return_inverse=True)
    weld = weld.ravel()
    tri = weld[faces]
    xx, y, z = v.T
    x = abs(xx)
    inside = np.interp(y, [.41,.51,.62,.69,.73], [.125,.13,.107,.095,.09])
    back = np.interp(y, [.41,.51,.59,.68], [-.018,.003,.05,.06])
    if role == 0:
        inside = np.interp(y, [.42,.53,.63,.73], [.137,.135,.11,.091])
        back = np.full_like(y,.102)
    side = np.minimum.reduce([x-inside, back-z, y-[.42,.434,.411][role]])
    if role == 1:
        sword = np.minimum.reduce([xx-.048, .505-y, -z-np.maximum(.102,.288-.54*y)])
        hilt = np.minimum.reduce([xx-.121, .51-y, y-.364, -z-.045])
        side = np.maximum.reduce([side, sword, hilt])
    arm = cut(v, tri, side, y < .7) & (y < .815)
    if role == 0:
        cape = np.zeros_like(arm)
    else:
        depth = np.interp(y, [0,.25,.43,.63], [.056,.048,.046,.063])
        score = np.maximum(z-depth, np.minimum(x-.159, z+.013))
        cape = cut(v, tri, score, (~arm) & (y < .59)) & ~arm & (y < .72)
    label = arm.astype(int) + 2*cape
    return label[weld]


def split(p, faces, label):
    # Duplicate boundary vertices on the fused gauntlet/hip and boot/cape
    # seams so no long triangles stretch across the gap in an attack pose.
    # Retain every triangle, matching extra vertices to the original UVs.
    y = p[:, 1]
    links = np.where((label == 1) & (y < .66), 1,
                     np.where((label == 2) & (y < .43), 2, 0))
    facegroup = links[faces]
    mixed = (facegroup.min(1) != facegroup.max(1)) & (y[faces].max(1) < .655)
    mixed &= (facegroup.max(1) != 2) | (y[faces].max(1) < .425) | (facegroup == 1).any(1)
    f = faces[mixed].copy()
    a, b, c = facegroup[mixed].T
    target = np.where((a == b) | (a == c), a, b)
    row, col = np.where(links[f] != target[:, None])
    pairs, remap = np.unique(np.column_stack([f[row,col], target[row]]), axis=0, return_inverse=True)
    f[row,col] = len(p) + remap.ravel()
    faces[mixed] = f
    return np.r_[np.arange(len(p)), pairs[:,0]], np.r_[label, pairs[:,1]]

def calibrate(doc,data,role):
    i=['player','varkhen','grim'].index(role)
    height=[1.78,2.15,2][i]
    prim=doc['meshes'][0]['primitives'][0]
    def read(k):
        a=doc['accessors'][k];v=doc['bufferViews'][a['bufferView']]
        dtype={5126:'<f',5125:'<u4',5123:'<u2'}[a['componentType']]
        dim={'SCALAR':1,'VEC3':3,'VEC4':4,'VEC2':2}[a['type']]
        return np.frombuffer(data,dtype,count=a['count']*dim,offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,dim).copy()
    def write(k,arr):
        a=doc['accessors'][k];v=doc['bufferViews'][a['bufferView']]
        data.extend(bytes(-len(data)%4))
        v.update(byteOffset=len(data),byteLength=arr.nbytes)
        a.update(count=len(arr),byteOffset=0)
        if 'min' in a:a.update(min=arr.min(0).tolist(),max=arr.max(0).tolist())
        data.extend(arr.tobytes())
    idx=prim['attributes'];arrays={k:read(a) for k,a in idx.items()}
    faces=read(prim['indices']).reshape(-1,3)
    theta=.733 if i==1 else 0
    c,s=np.cos(theta),np.sin(theta)
    rot=np.array([[c,0,-s],[0,1,0],[s,0,c]])
    pos=arrays['POSITION']/height@rot + [[.0115,0,.0098],[-.02185,0,.06624],[-.0005,0,-.0841]][i]
    pos[:,1]-=pos[:,1].min()
    arrays['POSITION']=(pos*height).astype('<f')
    arrays['NORMAL']=(arrays['NORMAL']@rot).astype('<f')
    p=pos*[-1,1,-1]
    label=regions(p,faces,i)
    mapping,label=split(p,faces,label)
    p=p[mapping];xx,y,z=p.T;x=abs(xx)
    w=np.zeros((len(p),22))
    def blend(a,b,t,weight=1):
        w[:,a]+=(1-t)*weight;w[:,b]+=t*weight
    arm=np.where(y<.655,label==1,smooth(.075,.16,x)*(1-smooth(.025,.092,z)))
    arm*=1-smooth(.664,.803,y)
    cape=(label==2)*(1-arm)*(1-smooth(.44,.65,y))
    if i==1:
        # The sword is part of the right hand in the supplied scan.
        tip=pos[np.argmin(pos[:,2]*-.8+pos[:,1])]
        for node in doc['nodes']:
            if node.get('name')=='BladeTip':
                node['translation']=(tip*height-[-.31175,.946,.086]).tolist()
    body=1-arm-cape
    blend(21,20,smooth(.12,.41,y),cape*(1-smooth(.42,.65,y)))
    w[:,19]+=cape*smooth(.42,.65,y)
    leg=body*(1-smooth(.36,.54,y))*smooth(.008,.07,x)
    body-=leg
    for s,a,b in [(1,10,16),(-1,6,13)]:
        side=(xx*s>0) if s==1 else (xx<=0)
        upper=smooth(.564,.672,y);palm=1-smooth(.489,.548,y)
        blend(a+2,a+1,1-palm,arm*side*(1-upper))
        blend(a,a-1,smooth(.703,.792,y),arm*side*upper)
        thigh=smooth(.218,.327,y)
        blend(b+2,b+1,smooth(.052,.114,y),leg*side*(1-thigh))
        w[:,b]+=leg*side*thigh
    for lo,hi,a,b in [(0,.56,0,1),(.56,.71,1,2),(.71,.84,2,3),(.84,1.1,3,4)]:
        blend(a,b,smooth(max(lo,hi-.115) if b<4 else lo,hi if b<4 else .907,y),body*(y>=lo)*(y<hi))
    # Diffuse the shoulder blend through connected surfaces, including UV seams.
    tag=np.where(y<.645,label,0)
    _,inv=np.unique(np.c_[p,tag],axis=0,return_inverse=True)
    inv=inv.ravel()
    tri=inv[faces];n=inv.max()+1
    rows,cols=tri.ravel(),tri[:,[1,2,0]].ravel()
    adj=coo_matrix((np.ones(len(rows)),(rows,cols)),shape=(n,n)).tocsr()
    adj=adj+adj.T
    denom=np.maximum(1,np.asarray(adj.sum(axis=1)))
    base=np.zeros((n,22));np.add.at(base,inv,w);base/=np.bincount(inv)[:,None]
    for k in range(8):base=.48*base+.52*(adj@base)/denom
    w=base[inv]
    bones=np.argsort(-w,axis=1)[:,:4];weights=np.take_along_axis(w,bones,axis=1)
    weights/=weights.sum(1,keepdims=True)
    assert np.isfinite(weights).all()
    for k,a in idx.items():
        arr=bones.astype('<u2') if k=='JOINTS_0' else weights.astype('<f') if k=='WEIGHTS_0' else arrays[k][mapping]
        write(a,arr)
    write(prim['indices'],faces.reshape(-1,1))
