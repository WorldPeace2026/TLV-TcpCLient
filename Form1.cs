using System;
using System.Collections.Generic;

using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net.Sockets;
using System.IO;


namespace 串口
{
    public partial class Form1 : Form
    {
        private TcpClient _tcpClient;
        private NetworkStream _stream;
        private bool _isReceiving = false;
        private System.Timers.Timer _heartbeatTimer;
        public Form1()
        {
            InitializeComponent();

        }

        private void ReceivingLoop()
        {
               List<byte> cache = new List<byte>();
        byte[] buf = new byte[1024];
        while(_isReceiving){
                try { int count = _stream.Read(buf,0,buf.Length);
                    if (count==0) { break; }
              
                    cache.AddRange(buf.Take(count));
                    while (_isReceiving)
                    {
                        if (cache.Count <5) { break; }
                        int payloadLength = BitConverter.ToInt32(cache.ToArray(), 1);
                        int totalLength = 1 + 4 + payloadLength;
                        if (cache.Count < totalLength)
                        { break; }
                            byte head = cache[0];

                            byte[] payloadData = cache.Skip(5).Take(payloadLength).ToArray();
                            ParseMessage(head, payloadData);
                            cache.RemoveRange(0, totalLength);
                        
                    }
                    

                }
                catch (Exception ex){ Print("解析数据包失败：" + ex.Message);
                    _isReceiving = false; // 标记停止接收
                    break;
                }
                 
   }


}

private void ParseMessage(byte head, byte[] payloadData)
        {
            try
            {
                switch (head)
                {
                    case 0x01:
                        string textMsg = Encoding.GetEncoding("GBK").GetString(payloadData);
                        Print(textMsg);
                        break;
                    case 0x02:
                        SaveFile(payloadData);
                        break;
                    default:
                        Print("收到未知类型的数据包！标签为：" + head);
                        break;
                }
            }
            catch (Exception ex){ Print("包裹数据损坏或解析失败：" + ex.Message); }
            }





        private void SendMessage(byte head, string msg)

        {
   
            byte[] buffer = Encoding.GetEncoding("GBK").GetBytes(msg);
            int len = buffer.Length;
            byte[] lenBytes = BitConverter.GetBytes(len);
            byte[] sendBuf = new byte[1 + 4 + len];
            sendBuf[0] = head;
            Array.Copy(lenBytes, 0, sendBuf, 1, 4);
            Array.Copy(buffer, 0, sendBuf, 5, len);
            _stream.Write(sendBuf, 0, sendBuf.Length);
            //byte[] payloadData = Encoding.GetEncoding("GBK").GetBytes(msg);
            //int len = payloadData.Length;
            //byte[] lenBytes = BitConverter.GetBytes(len);
            //byte[] sendBox = new byte[1 + 4 + len];
            //sendBox[0] = head;
            //Array.Copy(lenBytes, 0, sendBox, 1, 4);
            //Array.Copy(payloadData, 0, sendBox, 5, len);
            ////5
            //_stream.Write(sendBox, 0, sendBox.Length);
        }



        private void SaveFile(byte[] data)
        {
            // 自动保存到固定路径（或改进为接收完整文件后再保存）
            string path = $"ReceivedFile_{DateTime.Now:yyyyMMddHHmmss}.dat";
            File.WriteAllBytes(path, data);
            Print($"文件已保存至：{Path.GetFullPath(path)}");
        }
        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private async void btnConnect_Click(object sender, EventArgs e)
        {
            btnConnect.Enabled = false;
         
            try
            {
                _tcpClient = new TcpClient();
                await _tcpClient.ConnectAsync("127.0.0.1", 8080);
                Print("连接成功！");
                _stream = _tcpClient.GetStream();
                _isReceiving = true;

                _ = Task.Run(()=>ReceivingLoop());
                _heartbeatTimer = new System.Timers.Timer(3000);
                _heartbeatTimer.Elapsed += SendHeartbeat;
                _heartbeatTimer.Start();
            }
            catch (Exception ex) {
                tbRecv.Text= $"出现了错误：{ex}";
            }
        }

        private void SendHeartbeat (object sender, System.Timers.ElapsedEventArgs e)
        {
            if (_isReceiving && _stream != null)
            {
                try {
                    SendMessage(0x99, "");
                }
                catch { }
                
                }

        }
        private void btnDisconnect_Click(object sender, EventArgs e)
        {
            _isReceiving= false;
            if(_stream != null)
            { _stream.Close();  }
            if(_tcpClient != null) { _tcpClient.Close(); }
            btnConnect.Enabled= true;
            Print("已主动断开连接。");
            _heartbeatTimer?.Stop();
;        }

        private void btnSend_Click(object sender, EventArgs e)
        {
            try
            {
                string msg = this.tbSend.Text.Trim();
                SendMessage(0x01,msg);
            }
            catch (Exception ex)
            {
                Print("发送数据失败：" + ex.Message);
            }
        }

        private void Print(string msg)
        {
            this.Invoke(new Action (() => { tbRecv.AppendText($"[{DateTime.Now}] {msg}\r\n"); 
            }));
        }

        private void tbRecv_TextChanged(object sender, EventArgs e)
        {

        }

        private void tbSend_TextChanged(object sender, EventArgs e)
        {

        }
    }
}
