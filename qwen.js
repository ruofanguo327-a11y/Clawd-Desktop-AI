const {BrowserWindow,screen}=require('electron')
const path=require('path')
let chat
function present(w,pet){
 if(w.isDestroyed())return
 const r=(pet&&!pet.isDestroyed()?screen.getDisplayMatching(pet.getBounds()):screen.getPrimaryDisplay()).workArea
 if(w.isMinimized())w.restore()
 if(w.isMaximized())w.unmaximize()
 const [oldWidth,oldHeight]=w.getSize()
 const width=Math.min(oldWidth,r.width),height=Math.min(oldHeight,r.height)
 w.setBounds({x:r.x+Math.floor((r.width-width)/2),y:r.y+Math.floor((r.height-height)/2),width,height})
 w.setAlwaysOnTop(true,'floating')
 w.show();w.moveTop();w.focus();w.webContents.focus()
 clearTimeout(w.raiseTimer)
 w.raiseTimer=setTimeout(()=>{if(!w.isDestroyed())w.setAlwaysOnTop(false)},700)
}
module.exports=function openChat(pet){
 if(chat&&!chat.isDestroyed()){present(chat,pet);return}
 const width=456,height=610
 const w=chat=new BrowserWindow({width,height,minWidth:340,minHeight:375,show:false,title:'AI 对话 · Qwen 3.5 Fast',backgroundColor:'#faf9f6',autoHideMenuBar:true,webPreferences:{preload:path.join(__dirname,'qwen-preload.js'),sandbox:true,contextIsolation:true,nodeIntegration:false}})
 w.setMenu(null)
 w.webContents.setWindowOpenHandler(()=>({action:'deny'}))
 w.webContents.on('will-navigate',e=>e.preventDefault())
 let active
 w.on('closed',()=>{active?.abort();chat=null})
 w.once('ready-to-show',()=>present(w,pet))
 w.webContents.ipc.on('qwen-stop',()=>active?.abort())
 w.webContents.ipc.on('qwen-send',async(e,id,history)=>{
  if(active||!Array.isArray(history)||!history.length)return
  const controller=active=new AbortController()
  const emit=(type,value)=>{if(!w.isDestroyed())w.webContents.send('qwen-event',id,type,value)}
  const timer=setTimeout(()=>controller.abort('timeout'),1800000)
  try{
   const messages=[]
   // Reserve space for template, system prompt and generation. Ollama enforces the token limit.
   let budget=30000
   for(const m of history.slice(-201).reverse()){
    if(typeof m.content!=='string')break
    let cost=12
    for(const c of m.content){
     const cp=c.codePointAt(0)
     cost+=cp<128?(/[a-zA-Z ]/.test(c)?0.42:0.85):cp>=0x4e00&&cp<=0x9fff?1.25:cp>65535?3:1.6
    }
    if(cost>budget){if(!messages.length)throw Error('这条消息预计超出上下文，请分段发送。');break}
    messages.unshift({role:messages.length%2?'assistant':'user',content:m.content})
    budget-=cost
   }
   if(messages[0]?.role==='assistant')messages.shift()
   const res=await fetch('http://127.0.0.1:11434/api/chat',{method:'POST',redirect:'error',signal:controller.signal,headers:{'Content-Type':'application/json'},body:JSON.stringify({model:'qwen35-fast:latest',messages,options:{num_ctx:32768},think:false,stream:true})})
   if(!res.ok)throw Error(res.status===404?'未找到 qwen35-fast 模型。':'Ollama 请求失败（'+res.status+'）。')
   let buffer='',received=false,done=false,usage=null
   const decoder=new TextDecoder()
   function parse(line){
    if(!line.trim())return
    const obj=JSON.parse(line)
    if(obj.error)throw Error(obj.error)
    if(obj.message?.content){received=true;emit('text',obj.message.content)}
    if(obj.done){done=true;usage={tokens:obj.prompt_eval_count,rounds:(messages.length-1)/2}}
   }
   for await(const chunk of res.body){
    const lines=(buffer+decoder.decode(chunk,{stream:true})).split('\n')
    buffer=lines.pop()
    lines.forEach(parse)
   }
   parse(buffer+decoder.decode())
   if(!done||!received)throw Error('没有收到完整回复，请重试。')
   emit('done',usage)
  }catch(err){
   if(controller.signal.aborted)emit('error',controller.signal.reason==='timeout'?'生成超时，请重试。':'已停止生成')
   else emit('error',err.message==='fetch failed'?'无法连接本机 Ollama，请启动后重试。':err.message)
  }finally{clearTimeout(timer);active=null}
 })
 w.loadFile(path.join(__dirname,'qwen.html'))
}
