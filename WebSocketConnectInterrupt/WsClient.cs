using System;
using System.Diagnostics;
using System.Threading.Tasks;
using WebSocketSharp;

namespace WebSocketConnectInterrupt
{
    public class WsClient
    {
        private WebSocket _ws;
        private Stopwatch _stopwatch = new Stopwatch();

        public WsClient(string address)
        {
            _ws = new WebSocket(address);
            _ws.OnOpen += (sender, e) =>
            {
                _stopwatch.Stop();
                Console.WriteLine($"{DateTime.UtcNow}: Соединение установлено. Время работы: {_stopwatch.Elapsed}");
            };
            // Логика для автоматического реконнекта
            _ws.OnClose += async (sender, e) =>
            {
                _stopwatch.Stop();
                Console.WriteLine($"{DateTime.UtcNow}: Соединение закрыто. Причина: {e.Reason}. Код: {e.Code}. Время работы: {_stopwatch.Elapsed}");
                await Task.Delay(5000);
                Connect(); // Реконнект
            };
            _ws.OnError += (sender, e) =>
            {
                _stopwatch.Stop();
                Console.WriteLine($"{DateTime.UtcNow}: Ошибка: {e.Message}. Время работы: {_stopwatch.Elapsed}");
            };
            Connect();
        }

        public void Connect()
        {
            Console.WriteLine($"{DateTime.UtcNow}: Начинаем коннект");
            _stopwatch.Restart();
            _ws.ConnectAsync();
        }
    }
}