using System;
using System.Threading.Tasks;
using WebSocketSharp;
using WebSocketSharp.Server;

namespace WebSocketConnectInterrupt
{
    public static class WsServer
    {
        public static async void Run()
        {
            Console.WriteLine($"{DateTime.UtcNow}: Сервер будет запущен через 5 секунд...");
            await Task.Delay(5000);
            var wssv = new WebSocketServer("ws://127.0.0.1:8080");
            wssv.AddWebSocketService<Echo>("/Echo");
            Console.WriteLine($"{DateTime.UtcNow}: Стартуем сервер");
            wssv.Start();
            Console.WriteLine($"{DateTime.UtcNow}: Сервер запущен!");
            
        }
    }
    
    public class Echo : WebSocketBehavior
    {
        protected override void OnMessage(MessageEventArgs e)
        {
            // Обработка сообщений
            Send(e.Data);
        }
    }
}