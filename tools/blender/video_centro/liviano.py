"""Copia liviana (720p, menos de 30 MB) del video final.
blender -b --factory-startup --python liviano.py -- VIDEO.mp4 MEZCLA.wav SALIDA.mp4"""
import bpy, sys
V, W, O = sys.argv[sys.argv.index('--') + 1:]; sc = bpy.context.scene; se = sc.sequence_editor_create(); S = getattr(se, 'strips', None) or se.sequences
s = S.new_movie('v', V, 1, 1); s.transform.scale_x = s.transform.scale_y = 2 / 3 if s.elements[0].orig_width == 1920 else 1; n = s.frame_final_duration; S.new_sound('a', W, 2, 1)
r = sc.render; r.resolution_x, r.resolution_y, r.resolution_percentage, r.fps = 1280, 720, 100, 24; sc.view_settings.view_transform = 'Standard'; sc.sequencer_colorspace_settings.name = 'sRGB'; sc.frame_start, sc.frame_end = 1, n
r.image_settings.file_format = 'FFMPEG'; f = r.ffmpeg; f.format = 'MPEG4'; f.codec = 'H264'; f.constant_rate_factor = 'NONE'; f.video_bitrate = 1350; f.maxrate = 2200; f.buffersize = 3000; f.gopsize = 48; f.audio_codec = 'AAC'; f.audio_bitrate = 128; f.audio_mixrate = 48000; f.audio_channels = 'STEREO'
r.filepath = O; bpy.ops.render.render(animation=True); print('LISTO', n)
