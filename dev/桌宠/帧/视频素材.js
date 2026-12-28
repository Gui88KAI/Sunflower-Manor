/* 给视频生成工具用的图：纯绿底，裂隙、人物的起止画面和三视图 */
const G='#00b140',W2=1080,H2=1440,bg=()=>{const c=mk(W2,H2),g=c.getContext('2d');g.fillStyle=G;g.fillRect(0,0,W2,H2);g.imageSmoothingQuality='high';return [c,g]};
const me=await canvasOf(D+'al_base_front.png');keyIt(me);const full=await img(D+'rift-full.png'),crack=await img(D+'rift-crack.png');
const put=(g,k=760/870,fx=540,fy=1340)=>g.drawImage(me,fx-438*k,fy-1090*k,me.width*k,me.height*k);
let [a,ga]=bg();ga.drawImage(crack,0,0);await save(a,'v1.png');
let [b,gb]=bg();put(gb);await save(b,'v2.png');
let [c,gc]=bg();gc.drawImage(full,0,0);await save(c,'v3.png');
const s=mk(1920,1080),gs=s.getContext('2d');gs.fillStyle=G;gs.fillRect(0,0,1920,1080);gs.imageSmoothingQuality='high';let X=60;for(const n of ['front','side','back']){const im=await img(D+'c2_'+n+'_cut.png'),k=960/im.height;gs.drawImage(im,X,60,im.width*k,960);X+=im.width*k+40}await save(s,'v4.png');
const v=mk(1620,760),gv=v.getContext('2d');gv.fillStyle='#222';gv.fillRect(0,0,1620,760);[a,b,c].forEach((q,i)=>gv.drawImage(q,i*330,0,320,427));gv.drawImage(s,990,0,620,349);return save(v,'_p1.jpg',.92)
