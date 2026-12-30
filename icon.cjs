// Rebuild the multi-resolution Windows icon with Node and sharp.
const sharp=require('sharp'), fs=require('fs');
(async function build(){
 const sizes=[16,20,24,32,40,48,64,128,256];
 const iconDirectory=Buffer.alloc(6+16*sizes.length), bitmapImages=[];
 iconDirectory.writeUInt16LE(1,2);iconDirectory.writeUInt16LE(sizes.length,4);
 let imageOffset=iconDirectory.length;
 for(const [imageIndex,iconSize] of sizes.entries()){
   const rgbaPixels=await sharp('Scout.svg',{density:288}).resize(iconSize,iconSize).ensureAlpha().raw().toBuffer();
   const maskStride=4*Math.ceil(iconSize/32), bitmap=Buffer.alloc(40+iconSize*iconSize*4+maskStride*iconSize);
   bitmap.writeUInt32LE(40);bitmap.writeUInt32LE(iconSize,4);bitmap.writeUInt32LE(iconSize*2,8);
   bitmap.writeUInt16LE(1,12);bitmap.writeUInt16LE(32,14);
   for(let pixelRow=0;pixelRow<iconSize;pixelRow++)for(let pixelColumn=0;pixelColumn<iconSize;pixelColumn++){
     const sourcePixelOffset=(pixelRow*iconSize+pixelColumn)*4,bitmapPixelOffset=40+((iconSize-pixelRow-1)*iconSize+pixelColumn)*4;
     bitmap[bitmapPixelOffset]=rgbaPixels[sourcePixelOffset+2];bitmap[bitmapPixelOffset+1]=rgbaPixels[sourcePixelOffset+1];bitmap[bitmapPixelOffset+2]=rgbaPixels[sourcePixelOffset];bitmap[bitmapPixelOffset+3]=rgbaPixels[sourcePixelOffset+3];
     if(!rgbaPixels[sourcePixelOffset+3])bitmap[40+4*iconSize*iconSize+(iconSize-pixelRow-1)*maskStride+(pixelColumn>>3)]|=128>>(pixelColumn%8);
   }
   const directoryEntryOffset=6+imageIndex*16;iconDirectory[directoryEntryOffset]=iconDirectory[directoryEntryOffset+1]=iconSize%256;
   iconDirectory.writeUInt16LE(1,directoryEntryOffset+4);iconDirectory.writeUInt16LE(32,directoryEntryOffset+6);
   iconDirectory.writeUInt32LE(bitmap.length,directoryEntryOffset+8);iconDirectory.writeUInt32LE(imageOffset,directoryEntryOffset+12);
   bitmapImages.push(bitmap);imageOffset+=bitmap.length;
 }
 fs.writeFileSync('Scout.ico',Buffer.concat([iconDirectory,...bitmapImages]));
})();
