const $=s=>document.querySelector(s), log=$('main'), box=$('textarea'), send=$('#send'), clearBtn=$('#clear'), welcome=$('#welcome'), hint=$('#hint')
let messages=[],id=0,busy=false,answer,reply,question,copyBtn
function update(){
 send.disabled=!busy&&(!box.value.trim()||box.value.length>22000)
 send.textContent=busy?'停止':'发送'
 clearBtn.disabled=busy||!log.querySelector('article')
 hint.textContent=busy?'正在本机生成…':box.value.length>22000?'超过 22,000 字符，请分段':box.value.length>=1000?box.value.length+' / 22,000':'Enter 发送 · Shift + Enter 换行'
}
function add(parent,tag,text='',name=''){
 const el=document.createElement(tag);el.className=name;el.textContent=text;parent.append(el);return el
}
function bottom(){log.scrollTop=log.scrollHeight}
box.oninput=update
box.onkeydown=e=>{
 if(e.key==='Enter'&&!e.shiftKey&&!e.isComposing&&e.keyCode!==229){
  e.preventDefault()
  if(!busy&&!send.disabled)send.click()
 }
}
clearBtn.onclick=()=>{messages=[];$('#ctx').textContent='本地 · 32K 上下文';log.replaceChildren(welcome);update();box.focus()}
$('form').onsubmit=e=>{
 e.preventDefault()
 if(busy){window.localChat.stop();return}
 question=box.value.trim()
 if(!question||box.value.length>22000)return
 welcome.remove()
 add(log,'article',question,'me')
 const row=add(log,'article'),bar=add(row,'div','Qwen 3.5 Fast','bar')
 copyBtn=add(bar,'button','复制')
 copyBtn.hidden=true
 reply=add(row,'div','正在等待本地模型…')
 copyBtn.onclick=async()=>{
  try{await navigator.clipboard.writeText(row.querySelector('div+div').textContent);bar.lastChild.textContent='已复制'}
  catch{bar.lastChild.textContent='请手动复制'}
  setTimeout(()=>bar.lastChild.textContent='复制',1500)
 }
 answer='';busy=true;box.value='';update();bottom();box.focus()
 window.localChat.send(++id,[...messages.slice(-200),{role:'user',content:question}])
}
window.localChat.listen((n,type,value)=>{
 if(n!==id||!busy)return
 const follow=log.scrollHeight-log.clientHeight-log.scrollTop<65
 if(type==='text'){answer+=value;reply.textContent=answer}
 else{
  busy=false;copyBtn.hidden=!answer
  if(type==='done'){
   $('#ctx').textContent=(value?.tokens?value.tokens.toLocaleString()+' / 32,768':'本地 · 32K')
   $('#ctx').title='本次输入 token 数 / 上下文上限，发送了 '+value.rounds+' 轮历史对话'
   messages.push({role:'user',content:question},{role:'assistant',content:answer});messages=messages.slice(-200)}
  else{reply.textContent=answer;add(reply.parentNode,'small',value);if(!box.value)box.value=question}
  update()
 }
 if(follow)bottom()
})
update()
