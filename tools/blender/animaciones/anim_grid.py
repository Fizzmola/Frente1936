import bpy, sys, glob, numpy as np
A = sys.argv[sys.argv.index("--") + 1:]
files = sorted(glob.glob(A[0])); cols = int(A[2])
ims = []
for f in files:
    im = bpy.data.images.load(f); w, h = im.size
    ims.append(np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4))
h, w = ims[0].shape[:2]; rows = (len(ims) + cols - 1) // cols
out = np.ones((rows * h, cols * w, 4), dtype=np.float32)
for i, a in enumerate(ims):
    r, c = i // cols, i % cols
    out[(rows - 1 - r) * h:(rows - r) * h, c * w:(c + 1) * w] = a
img = bpy.data.images.new("g", cols * w, rows * h); img.pixels = out.ravel(); img.filepath_raw = A[1]; img.file_format = "PNG"; img.save()
print("GRID", len(ims), [f.split("\\")[-1].split("/")[-1] for f in files])
