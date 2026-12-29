const fs=require('fs'),crypto=require('crypto');
function read(file){const b=fs.readFileSync(file),h=JSON.parse(b.toString('utf8',16,16+b.readUInt32LE(12))),off=8+b.readUInt32LE(4),files={};
function walk(d,p=''){for(const [k,v] of Object.entries(d.files)){if(v.files)walk(v,p+k+'/');else if(v.offset!=null)files[p+k]=b.subarray(off+Number(v.offset),off+Number(v.offset)+v.size)}}walk(h);return {files,h,b}}
const path=require("path"),hash=b=>crypto.createHash('sha256').update(b).digest('hex');
const {files,h,b}=read(process.argv[2]);
if(hash(b)!=="b9a99ff800e36644d964f5460831eb23389a15d858718d2a3a2dcc22bb501b1e")throw Error("Expected original Windows Clawd on Desk 1.8.0 app.asar");
for(const name of ["main.js","menu.js","pet-window-runtime.js","qwen.js","qwen-preload.js","qwen.html","qwen-ui.js"]){
 const data=fs.readFileSync(path.join(__dirname,name));
 files["src/"+name]=data;
 h.files.src.files[name]={size:data.length,offset:"0",integrity:{algorithm:"SHA256",hash:hash(data),blockSize:4194304,blocks:[hash(data)]}};
}
let size=0,parts=[];
for(const [name,data] of Object.entries(files)){
 const item=name.split('/').reduce((d,n)=>d.files[n],h);
 item.offset=String(size);size+=data.length;parts.push(data);
}
const j=Buffer.from(JSON.stringify(h)),header=Buffer.alloc(16+Math.ceil(j.length/4)*4);
[4,header.length-8,header.length-12,j.length].forEach((n,i)=>header.writeUInt32LE(n,i*4));j.copy(header,16);
fs.mkdirSync(path.join(__dirname,'build'),{recursive:true});
fs.writeFileSync(path.join(__dirname,'build','app.asar'),Buffer.concat([header,...parts]));

