using System;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace XRHardwareBridge
{
    public sealed class XRUdpTransport : IDisposable
    {
        private readonly string targetIp;
        private readonly int targetPort;
        private UdpClient client;
        private IPEndPoint endpoint;

        public XRUdpTransport(string targetIp, int targetPort)
        {
            this.targetIp = targetIp;
            this.targetPort = targetPort;
        }

        public bool IsOpen { get { return client != null; } }

        public bool Open()
        {
            try
            {
                endpoint = new IPEndPoint(IPAddress.Parse(targetIp), targetPort);
                client = new UdpClient();
                client.Client.SendTimeout = 10;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError("XR UDP transport open failed: " + ex.Message);
                Close();
                return false;
            }
        }

        public bool Send(byte[] frame)
        {
            if (client == null && !Open())
            {
                return false;
            }

            try
            {
                client.Send(frame, frame.Length, endpoint);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("XR UDP transport send failed: " + ex.Message);
                Close();
                return false;
            }
        }

        public void Close()
        {
            if (client != null)
            {
                client.Close();
                client = null;
            }
        }

        public void Dispose()
        {
            Close();
        }
    }
}