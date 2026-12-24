"""Monta cuadros, rotulos, subtitulos y audio en un MP4 (editor de video de Blender).
blender -b --factory-startup --python montar.py -- CUADROS ROTULOS SALIDA.mp4 [ini fin]"""
import bpy, sys, json, os
A = sys.argv[sys.argv.index('--') + 1:]; CU, RO, SAL = A[:3]; P = json.load(open(RO + '/plan.json', encoding='utf8')); sc = bpy.context.scene; se = sc.sequence_editor_create(); S = getattr(se, 'strips', None) or se.sequences
def fundido(s, a, b, d=8):
    for f, v in ((a, 0), (a + d, 1), (b - d, 1), (b, 0)): s.blend_alpha = v; s.keyframe_insert('blend_alpha', frame=f)
def capa(fn, ca, a, b, d=8):
    s = S.new_image(os.path.basename(fn), fn, ca, a); s.frame_final_duration = max(1, b - a); s.blend_type = 'ALPHA_OVER'; fundido(s, a, b, d); return s
for p in P['plan']:
    d = f"{CU}/{p['id']}"; s = S.new_image(p['id'], f'{d}/0001.jpg', 1, p['ini'] + 1)
    for f in range(2, p['n'] + 1): s.elements.append(f'{f:04d}.jpg')
    s.frame_final_duration = p['n']
    if p['ini'] == 0 or p['id'][:2] == '15':
        pr = [(1, 0), (14, 1)] if p['ini'] == 0 else [(P['total'] - 22, 1), (P['total'], 0)]
        for f, v in pr: s.color_multiply = v; s.keyframe_insert('color_multiply', frame=f)
    t = f"{RO}/tit_{p['id']}.png"
    if os.path.exists(t): capa(t, 3, p['ini'] + 8, min(p['ini'] + p['n'] - 4, p['ini'] + (110 if p['id'][:2] not in ('00', '15') else 400)), 10)
    for fn, a, b in p['subs']: capa(f'{RO}/{fn}', 4, a + 1, b + 1, 3)
S.new_sound('audio', RO + '/mezcla.wav', 6, 1)
r = sc.render; r.resolution_x, r.resolution_y, r.resolution_percentage, r.fps = 1920, 1080, 100, 24; sc.view_settings.view_transform = 'Standard'; sc.sequencer_colorspace_settings.name = 'sRGB'
sc.frame_start, sc.frame_end = (int(A[3]), int(A[4])) if len(A) > 4 else (1, P['total']); r.image_settings.file_format = 'FFMPEG'; f = r.ffmpeg; f.format = 'MPEG4'; f.codec = 'H264'; f.constant_rate_factor = 'HIGH'; f.ffmpeg_preset = 'GOOD'; f.gopsize = 24; f.audio_codec = 'AAC'; f.audio_bitrate = 192; f.audio_mixrate = 48000; f.audio_channels = 'STEREO'
r.filepath = SAL; bpy.ops.render.render(animation=True); print('LISTO', SAL, sc.frame_end)
