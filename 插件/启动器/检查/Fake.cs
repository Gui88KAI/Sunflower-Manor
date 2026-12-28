using System;using System.Drawing;using System.Threading;using System.Windows.Forms;
static class F{[STAThread]static void Main(){Thread.Sleep(3000);var f=new Form{Text="FakeClaude",Bounds=new Rectangle(200,100,1400,900),StartPosition=FormStartPosition.Manual,BackColor=Color.White};var t=new System.Windows.Forms.Timer{Interval=70000};t.Tick+=(s,e)=>f.Close();t.Start();Application.Run(f);}}
