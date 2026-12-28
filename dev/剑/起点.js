/* 视频的起点图：1080×1920，纯蓝底；一个单位 K 个像素，石堆底边中间在 (540, 1850) */
const K=1.088,c=await scene(1080,1920,K,540,1850,{who:'base'});await save('_start.png',c);const s=await sword();return [s.width,s.height,(s.width/s.height).toFixed(3)]
