from geometry import *
for a,p,fs,e in meshes():
 if a not in (0,2,3,7,5):continue
 print(a)
 for j,(u,v) in enumerate(zip(e,e[1:])):
  if a in (3,7):
   if v-u<425 and j not in (438,441,697,698,898,979,1236,1436,1516):continue
  elif a==5:
   if v-u<2000:continue
  else:
   if a==0 and j not in (125,131,138,145,154,179,180,182,190,219,220,232,242,244,254):continue
   if a==2 and j not in (152,160,164,168,177,180,192,222,223,224,227,232,300,307):continue
  print(j,v-u,report(p,fs[u:v]))
