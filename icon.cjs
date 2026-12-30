// Rebuild the multi-resolution Windows icon with Node and sharp.
const sharp=require('sharp'), fs=require('fs');
(async function build(){
 const sizes=[16,20,24,32,40,48,64,128,256];
 const dir=Buffer.alloc(6+16*sizes.length), images=[];
 dir.writeUInt16LE(1,2);dir.writeUInt16LE(sizes.length,4);
 let offset=dir.length;
 for(const [i,n] of sizes.entries()){
   const raw=await sharp('Scout.svg',{density:288}).resize(n,n).ensureAlpha().raw().toBuffer();
   const stride=4*Math.ceil(n/32), bmp=Buffer.alloc(40+n*n*4+stride*n);
   bmp.writeUInt32LE(40);bmp.writeUInt32LE(n,4);bmp.writeUInt32LE(n*2,8);
   bmp.writeUInt16LE(1,12);bmp.writeUInt16LE(32,14);
   for(let y=0;y<n;y++)for(let x=0;x<n;x++){
     const pos=(y*n+x)*4,p=40+((n-y-1)*n+x)*4;
     bmp[p]=raw[pos+2];bmp[p+1]=raw[pos+1];bmp[p+2]=raw[pos];bmp[p+3]=raw[pos+3];
     if(!raw[pos+3])bmp[40+4*n*n+(n-y-1)*stride+(x>>3)]|=128>>(x%8);
   }
   const j=6+i*16;dir[j]=dir[j+1]=n%256;
   dir.writeUInt16LE(1,j+4);dir.writeUInt16LE(32,j+6);
   dir.writeUInt32LE(bmp.length,j+8);dir.writeUInt32LE(offset,j+12);
   images.push(bmp);offset+=bmp.length;
 }
 fs.writeFileSync('Scout.ico',Buffer.concat([dir,...images]));
})();
