using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace WebSocketConnectInterrupt
{
    public class ProxyServer
    {
        private TcpListener _listener;
        private bool _isRunning;
        private readonly int _localPort;
        private readonly string _targetHost;
        
        public ProxyServer(int localPort, string targetHost)
        {
            _localPort = localPort;
            _targetHost = targetHost;
        }
        
        public async Task StartAsync()
        {
            _listener = new TcpListener(IPAddress.Any, _localPort);
            _listener.Start();
            _isRunning = true;

            Console.WriteLine($"Proxy server started on port {_localPort}");
            Console.WriteLine($"Forwarding to {_targetHost}");

            while (_isRunning)
            {
                try
                {
                    var tcpClient = await AcceptTcpClientAsync(_listener);
                    _ = Task.Run(() => HandleClientAsync(tcpClient));
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error accepting client: {ex.Message}");
                }
            }
        }
        
        private async Task<TcpClient> AcceptTcpClientAsync(TcpListener listener)
        {
            return await Task.Factory.FromAsync(listener.BeginAcceptTcpClient, 
                listener.EndAcceptTcpClient, null);
        }
        
        private async Task HandleClientAsync(TcpClient client)
        {
            var clientEndpoint = client.Client.RemoteEndPoint;
            Console.WriteLine($"Client connected: {clientEndpoint}");

            try
            {
                var context = new ProxyContext(client, _targetHost);
                await ExecuteScenarioAsync(context);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error handling client {clientEndpoint}: {ex.Message}");
            }
            finally
            {
                client?.Close();
                Console.WriteLine($"Client disconnected: {clientEndpoint}");
            }
        }
        
        private async Task ExecuteScenarioAsync(ProxyContext context)
        {
            Console.WriteLine("Executing scenario: 10s OnlyReceive -> FullProxy");

            //await context.NoReceive(TimeSpan.FromSeconds(10));
            //await context.OnlyReceive(TimeSpan.FromSeconds(10));
            await context.FullProxy();
        }

        public void Stop()
        {
            _isRunning = false;
            _listener?.Stop();
            Console.WriteLine("Proxy server stopped");
        }
    }
        
    public class ProxyContext
    {
        private readonly TcpClient _client;
        private readonly string _targetHost;
        private readonly NetworkStream _clientStream; 
        private TcpClient _server;
        private NetworkStream _serverStream;

        public ProxyContext(TcpClient client, string targetHost)
        {
            _client = client;
            _targetHost = targetHost;
            _clientStream = client.GetStream();
        }

        public async Task NoReceive(TimeSpan duration)
        {
            Console.WriteLine($"NoReceive mode for {duration.TotalSeconds}s");
            
            using (var cts = new CancellationTokenSource(duration))
            {
                try
                {
                    await Task.Delay(duration, cts.Token);
                }
                catch (OperationCanceledException) { }
            }
            
            Console.WriteLine("NoReceive mode finished");
        }

        /// <summary>
        /// Принимает данные от клиента, но не проксирует их
        /// </summary>
        public async Task OnlyReceive(TimeSpan duration)
        {
            Console.WriteLine($"OnlyReceive mode for {duration.TotalSeconds}s (buffering data)");
            
            using (var cts = new CancellationTokenSource(duration))
            {
                var buffer = new byte[4096];
                
                try
                {
                    while (!cts.Token.IsCancellationRequested && _client.Connected)
                    {
                        if (_clientStream.DataAvailable)
                        {
                            var bytesRead = await _clientStream.ReadAsync(buffer, 0, buffer.Length, cts.Token);
                            if (bytesRead == 0) break;
                        }
                        else
                        {
                            await Task.Delay(50, cts.Token); 
                        }
                    }
                }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error in OnlyReceive: {ex.Message}");
                }
            }
            
            Console.WriteLine($"OnlyReceive mode finished.");
        }
        
        public async Task FullProxy(CancellationToken cancellationToken = default)
        {
            Console.WriteLine("FullProxy mode started");
            
            try
            {
                if (_server == null || !_server.Connected)
                {
                    await ConnectToServerAsync();
                }

                var clientToServer = ForwardDataAsync(_clientStream, _serverStream, "Client->Server", cancellationToken);
                var serverToClient = ForwardDataAsync(_serverStream, _clientStream, "Server->Client", cancellationToken);

                await Task.WhenAny(clientToServer, serverToClient);
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("FullProxy cancelled");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in FullProxy: {ex.Message}");
            }
            finally
            {
                _server?.Close();
                Console.WriteLine("FullProxy mode finished");
            }
        }

        
        private async Task ConnectToServerAsync()
        {
            Console.WriteLine($"Connecting to {_targetHost}...");
            
            _server = new TcpClient();
            await _server.ConnectAsync(_targetHost, 443);
            _serverStream = _server.GetStream();
            
            Console.WriteLine($"Connected to server");
        }

       private async Task ForwardDataAsync(Stream from, Stream to, string direction, CancellationToken cancellationToken)
        {
            var buffer = new byte[4096];
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    var bytesRead = await from.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                    if (bytesRead == 0) break;

                    await to.WriteAsync(buffer, 0, bytesRead, cancellationToken);
                    Console.WriteLine($"  {direction}: {bytesRead} bytes");
                }
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine($"{direction} forwarding cancelled");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in {direction} forwarding: {ex.Message}");
            }
        }
    }
}