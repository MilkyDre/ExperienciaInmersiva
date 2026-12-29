"""Pasa la maqueta de mesa (maqueta.py) a Unity: mallas, material y escena Centro_Maqueta. Uso: python3 maqueta_unity.py CARPETA_NPZ"""
import os, sys, re, hashlib, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import escena as E, escritura as W
A = E.ROOT + '/Assets/_Project/'; h = lambda n: hashlib.md5(('Maqueta/' + n).encode()).hexdigest(); ESC = .025      # 1:40, 1,26 m de largo
def carga(r):
    z = np.load(r); V, C, T = z['V'], z['C'], z['T']; _, i, inv = np.unique(np.c_[(V * 200).round(), C // 6], axis=0, return_index=True, return_inverse=True); F = inv.reshape(-1)[T]; F = F[(F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])]
    u, iv = np.unique(F, return_inverse=True); return V[i][u].astype('<f4'), C[i][u], iv.reshape(-1, 3).astype('<u4')
def meta(ruta, guid, resto): open(ruta + '.meta', 'w', newline='\n').write(f'fileFormatVersion: 2\nguid: {guid}\n{resto}')
NAT = 'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 0\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
def malla(i, nombre, V, C, T, pl):
    D = np.zeros(len(V), [('p', '<f4', 3), ('c', 'u1', 4)]); D['p'] = V; D['c'][:, :3] = C; D['c'][:, 3] = 255; D = D.tobytes(); lo, hi = V.min(0), V.max(0); b = pl
    can = '    m_Channels:\n' + ''.join('    - stream: 0\n      offset: %d\n      format: %d\n      dimension: %d\n' % {0: (0, 0, 3), 3: (12, 2, 4)}.get(k, (0, 0, 0)) for k in range(14))
    b = re.sub(r'    m_Channels:\n(?:    - stream.*\n(?:      .*\n){3})+', lambda q: can, b)
    for pat, val in ((r'm_Name: .*', 'm_Name: ' + nombre), (r'indexCount: \d+', f'indexCount: {T.size}'), (r'vertexCount: \d+', f'vertexCount: {len(V)}'), (r'm_VertexCount: \d+', f'm_VertexCount: {len(V)}'), (r'm_IndexBuffer: \w*', 'm_IndexBuffer: ' + T.tobytes().hex()), (r'm_IndexFormat: \d', 'm_IndexFormat: 1'), (r'm_DataSize: \d+', f'm_DataSize: {len(D)}'), (r'_typelessdata: \w*', '_typelessdata: ' + D.hex())): b = re.sub(pat, lambda q: val, b, count=1)
    b = re.sub(r'm_Center: .*\n(\s+)m_Extent: .*', lambda q: 'm_Center: %s\n%sm_Extent: %s' % (W.v3((lo + hi) / 2), q.group(1), W.v3((hi - lo) / 2)), b); return '--- !u!43 &%d\n%s' % (i, b)
if __name__ == '__main__':
    pl = next(b['body'] for b in E.blocks(A + 'Art/Models/Moderno/Terminaciones.asset')[1].values() if E.field(b['body'], 'm_Name') == 'Tablas RV'); d = A + 'Art/Models/Maqueta'; os.makedirs(d, exist_ok=True); out = '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'; alto = {}
    for i, (f, n) in enumerate((('alto', 'Maqueta Piso 1'), ('bajo', 'Maqueta Piso -1'))): V, C, T = carga(f'{sys.argv[1]}/maqueta_{f}.npz'); alto[i] = V; out += malla(4300000 + 2 * i, n, V, C, T, pl); print(n, len(T), 'triangulos', len(V), 'vertices')
    open(d + '/Maqueta.asset', 'w', newline='\n').write(out); meta(d + '/Maqueta.asset', h('mallas'), NAT); meta(d, h('carpeta'), 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
    open(d + '/Maqueta.mat', 'w', newline='\n').write('''%%YAML 1.1
%%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: Maqueta
  m_Shader: {fileID: 4800000, guid: %s, type: 3}
  m_EnableInstancingVariants: 1
  m_CustomRenderQueue: -1
''' % h('shader')); meta(d + '/Maqueta.mat', h('material'), NAT.replace('mainObjectFileID: 0', 'mainObjectFileID: 2100000'))
    meta(A + 'Shaders/MaquetaPintada.shader', h('shader'), 'ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'); meta(A + 'Scripts/Runtime/MaquetaDeMesa.cs', h('script'), '')
    pre, bl = E.blocks(A + 'Scenes/Centro_Planos.unity'); s = W.Escena(A + 'Scenes/Centro_Planos.unity'); cam = bl[933917382]['body']
    for k in [k for k, b in s.bl.items() if b['cls'] not in (29, 104, 157, 196)]: del s.bl[k]
    s.orden = list(s.bl)
    CAB = W.CAB; raiz_g, raiz = s._go('Maqueta de mesa', [s._tr((0, 0, 0), (0, 0, 0, 1), (ESC,) * 3, 0)]); hijos = []
    for i, n in enumerate(('Piso 1', 'Piso -1')):
        ref = '{fileID: %d, guid: %s, type: 2}' % (4300000 + 2 * i, h('mallas')); lo, hi = alto[i].min(0), alto[i].max(0)
        hijos.append(s._go(n, [s._tr((0, 0, 0), (0, 0, 0, 1), (1, 1, 1), raiz[0]), s._mf(ref), s._mr([h('material')], 0), s._bc(hi - lo, (lo + hi) / 2)], act=int(i == 0))[0])
    mb = s.nid(); s.agrega(114, 'MonoBehaviour:\n' + CAB + '  m_GameObject: {fileID: %d}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {fileID: 11500000, guid: %s, type: 3}\n  m_Name: \n  m_EditorClassIdentifier: \n  pisos:\n%s  escalaMinima: 0.01\n  escalaMaxima: 0.08\n' % (raiz_g, h('script'), ''.join('  - {fileID: %d}\n' % q for q in hijos)), mb)
    s.bl[raiz_g]['body'] = s.bl[raiz_g]['body'].replace('  m_Layer:', '  - component: {fileID: %d}\n  m_Layer:' % mb, 1)
    a = np.radians(38) / 2; cam = re.sub(r'm_ClearFlags: \d', 'm_ClearFlags: 2', cam); cam = re.sub(r'near clip plane: .*', 'near clip plane: 0.05', cam); cam = re.sub(r'field of view: .*', 'field of view: 45', cam); cg, ci = s._go('Camara', [s._tr((0, .95, -1.15), (np.sin(a), 0, 0, np.cos(a)), (1, 1, 1), 0), (20, lambda q: re.sub(r'm_GameObject: .*', 'm_GameObject: {fileID: %d}' % q, cam, count=1)), (81, lambda q: 'AudioListener:\n' + CAB + '  m_GameObject: {fileID: %d}\n  m_Enabled: 1\n' % q)])
    s.bl[cg]['body'] = s.bl[cg]['body'].replace('m_TagString: Untagged', 'm_TagString: MainCamera')
    s.agrega(1660057539, 'SceneRoots:\n  m_ObjectHideFlags: 0\n  m_Roots:\n  - {fileID: %d}\n  - {fileID: %d}\n' % (raiz[0], ci[0]), 9223372036854775807)
    r = A + 'Scenes/Centro_Maqueta.unity'; s.guarda(r); meta(r, h('escena'), 'DefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'); E.guids.cache_clear(); print('rotas', W.revisa(r), 'bloques', len(s.bl))
