const http=require('http'),fs=require('fs'),path=require('path');const root=path.join(__dirname,'..')
const T={'.html':'text/html; charset=utf-8','.js':'text/javascript; charset=utf-8','.png':'image/png','.jpg':'image/jpeg','.mp4':'video/mp4','.webp':'image/webp','.avif':'image/avif','.mjs':'text/javascript','.wasm':'application/wasm','.onnx':'application/octet-stream'}
http.createServer((q,r)=>{const u=new URL(q.url,'http://x');
 if(q.method==='POST'&&u.pathname==='/save'){const b=[];q.on('data',d=>b.push(d)).on('end',()=>{fs.writeFileSync(path.join(__dirname,path.basename(u.searchParams.get('name'))),Buffer.from(Buffer.concat(b).toString().replace(/^data:[^,]+,/,''),'base64'));r.end('ok')});return}
 const p=path.normalize(path.join(root,decodeURIComponent(u.pathname)));if(!p.startsWith(root)){r.writeHead(403);return r.end()}
 fs.readFile(p,(e,d)=>{if(e){r.writeHead(404);return r.end()}r.writeHead(200,{'content-type':T[path.extname(p)]||'application/octet-stream','cache-control':'no-store','cross-origin-opener-policy':'same-origin','cross-origin-embedder-policy':'require-corp','cross-origin-resource-policy':'same-origin'});r.end(d)})
}).listen(5199,'127.0.0.1',()=>console.log('up'))
