// 真引擎 + 真插件 + 照桌面端的办法接会话工具的假应用。不发话，不花额度。一般用 跑.sh。
// 用法：node 真引擎.js 引擎 临时目录 名字 开屏里选的（none 没选） busy|idle 工具几毫秒后接上（none 没有工具） 看几秒 [起来两秒后输的命令，不带斜杠：Git Bash 会把斜杠开头的改写成路径，变成一句真话发出去]
const {spawn}=require('child_process'),rl=require('readline'),fs=require('fs'),path=require('path')
const [,,exe,tmp,name,pick,mode,lateMs,secs,cmd]=process.argv,typed=cmd&&/^[a-z]+( |$)/.test(cmd)?'/'+cmd:''
const dir=path.join(tmp,'logs',name);fs.rmSync(dir,{recursive:true,force:true});fs.mkdirSync(dir,{recursive:true})
if(pick!=='none')fs.writeFileSync(path.join(dir,'sunflower-startup.json'),JSON.stringify({model:pick,at:Date.now(),sure:true}))
const T=Date.now(),app={title:'t',model:'claude-opus-5-6',effort:'high'},lines=[];const note=(s,at=Date.now())=>lines.push([at,s])
const MENU=['claude-opus-5-6','claude-sonnet-5-6','claude-fable-5-2','claude-haiku-5-5','claude-opus-5-5','claude-opus-4-8']
const server='ccd_session_mgmt'
const p=spawn(exe,['-p','--input-format','stream-json','--output-format','stream-json','--verbose','--setting-sources','project','--strict-mcp-config',...(lateMs==='none'?[]:['--mcp-config',JSON.stringify({mcpServers:{[server]:{type:'sdk',name:server}}})]),'--no-session-persistence','--model','claude-opus-5-6','--plugin-dir',path.join(tmp,'mod'),'--plugin-dir',path.join(__dirname,'记录插件')],{cwd:tmp,stdio:['pipe','pipe','pipe'],env:{...process.env,CLAUDE_CODE_ENTRYPOINT:'claude-desktop',SWTEST_DIR:dir.replace(/\\/g,'/')}})
let id=0,err='';const wait={};p.stderr.on('data',d=>err+=d)
const send=o=>p.stdin.write(JSON.stringify(o)+'\n')
const ask=(request,ms=30000)=>new Promise(r=>{const k='r'+(++id);const x=setTimeout(()=>r({subtype:'timeout'}),ms);wait[k]=v=>{clearTimeout(x);r(v)};send({type:'control_request',request_id:k,request})})
const text=(t,isError)=>({content:[{type:'text',text:t}],...(isError?{isError:true}:{})})
const record=m=>{if(app.model!==m){app.model=m;note('menu   '+m)}}
async function call(tool,a){
  if(tool==='get_session')return text(JSON.stringify(app))
  if(tool==='get_usage'){note('tool   get_usage '+JSON.stringify(a));return text(JSON.stringify({plan:{status:'ok',plan:'Pro',windows:[{label:'5-hour limit',percentUsed:86,resetsAt:new Date(Date.now()+3*36e5).toISOString(),resetsIn:'3h'},{label:'Weekly \u00b7 all models',percentUsed:13,resetsAt:new Date(Date.now()+6*864e5).toISOString(),resetsIn:'6d'}],extraUsage:{enabled:false,currency:'USD'}},context:{model:app.model}}))}
  note('tool   '+tool+' '+(a.model||a.effort))
  if(tool!=='set_session_model')return text('ok')
  if(!MENU.includes(a.model))return text(`Unknown model "${a.model}". Available: ${MENU.map(m=>`"${m}"`).join(', ')}.`,true)
  if(app.model===a.model)return text(`Nothing was changed: this session already uses "${a.model}".`)
  const was=app.model
  if(mode==='busy'){record(a.model);ask({subtype:'set_model',model:a.model}).then(r=>{note('engine answered '+r.subtype+' '+(r.error||''));if(r.subtype!=='success')record(was)});return text(`Asked this session's Claude Code for "${a.model}" from its next request on; it may refuse, and get_session reports the model it has then.`)}
  const r=await ask({subtype:'set_model',model:a.model});note('engine answered '+r.subtype+' '+(r.error||''))
  if(r.subtype!=='success')return text(`This session did not accept the switch to "${a.model}" (${r.error}). get_session reports the model it has now.`,true)
  record(a.model);return text(`Switched to "${a.model}".`)
}
const tools=[['get_session',{}],['set_session_model',{model:{type:'string'}}],['set_session_effort',{effort:{type:'string'}}],['get_usage',{}]].map(([n,props])=>({name:n,description:n,inputSchema:{type:'object',properties:{session_id:{type:'string'},...props}}}))
async function mcp(m){
  if(m.method==='initialize'){await new Promise(r=>setTimeout(r,Number(lateMs)));note('tools connected');return {protocolVersion:m.params.protocolVersion,capabilities:{tools:{}},serverInfo:{name:server,version:'1'}}}
  if(m.method==='tools/list')return {tools}
  if(m.method==='tools/call')return call(m.params.name,m.params.arguments||{})
  return {}
}
rl.createInterface({input:p.stdout}).on('line',async l=>{let m;try{m=JSON.parse(l)}catch(e){return}
  if(m.type==='control_response'){const r=m.response;wait[r.request_id]&&wait[r.request_id](r);return}
  if(m.type!=='control_request')return
  const q=m.request;let response={}
  if(q.subtype==='mcp_message'){const result=await mcp(q.message);response={mcp_response:{jsonrpc:'2.0',id:q.message.id??0,result}}}
  send({type:'control_response',response:{subtype:'success',request_id:m.request_id,response}})})
;(async()=>{
  const i=await ask({subtype:'initialize',...(lateMs==='none'?{}:{sdkMcpServers:[server]})});note('init '+i.subtype+' '+(i.error||''))
  if(typed)setTimeout(()=>{note('typed  '+typed);send({type:'user',message:{role:'user',content:typed},parent_tool_use_id:null,session_id:''})},2000)
  await new Promise(r=>setTimeout(r,Number(secs)*1000));p.stdin.end();setTimeout(()=>p.kill(),300)
  try{for(const l of fs.readFileSync(path.join(dir,'seen.log'),'utf8').split('\n')){const k=l.indexOf('\t');note(l.slice(k+1),Number(l.slice(0,k)))}}catch(e){note('no seen.log')}
  console.log('== '+[name,pick,mode,lateMs==='none'?'no tools':'tools+'+lateMs+'ms',typed||''].join('  '));for(const [at,s] of lines.sort((a,b)=>a[0]-b[0]))console.log('  '+((at-T)/1000).toFixed(1)+'s  '+s.slice(0,230))
  let quota='没读到';try{quota=fs.readFileSync(path.join(dir,'quota.txt'),'utf8')}catch(e){}
  console.log('  end: menu '+app.model+'   额度 '+quota);if(err)console.log('  stderr '+err.slice(0,300));setTimeout(()=>process.exit(),400)})()
