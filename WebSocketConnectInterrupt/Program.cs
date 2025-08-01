using System;
using System.Runtime.Remoting.Channels;
using System.Threading;
using WebSocketSharp;
using System.Threading.Tasks;

namespace WebSocketConnectInterrupt
{
    internal class Program
    {
        public static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            
            var proxy = new ProxyServer(8080, "wss://ws-fapi.binance.com/ws-fapi/v1");
            
            Console.CancelKeyPress += (sender, e) =>
            {
                e.Cancel = true;
                proxy.Stop();
            };

            _ = proxy.StartAsync();
            
            var wsClient = new WsClient("wss://127.0.0.1:8080");
            
            Console.ReadLine();
        }
        
    }
}