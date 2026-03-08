using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using UnityEngine;
using UnityEngine.UI;
using VanPursuit.Networking;

namespace VanPursuit.Networking
{
    public class LanHostInfo : MonoBehaviour
    {
        [SerializeField] private Text ipPortText;
        [SerializeField] private string labelPrefix = "Join:";

        private void Start()
        {
            Refresh();
        }

        public void Refresh()
        {
            if (ipPortText == null)
            {
                return;
            }

            ushort port = 7777;
            if (NetworkBootstrap.Instance != null)
            {
                port = NetworkBootstrap.Instance.Port;
            }

            ipPortText.text = $"{labelPrefix} {GetLocalIpv4Address()}:{port}";
        }

        public static string GetLocalIpv4Address()
        {
            var candidates = new List<string>();
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (IPAddress address in host.AddressList)
            {
                if (address.AddressFamily != AddressFamily.InterNetwork)
                {
                    continue;
                }

                string value = address.ToString();
                if (!value.StartsWith("169.254."))
                {
                    return value;
                }

                candidates.Add(value);
            }

            return candidates.Count > 0 ? candidates[0] : "0.0.0.0";
        }
    }
}
