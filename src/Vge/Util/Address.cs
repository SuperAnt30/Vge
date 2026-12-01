using System.Globalization;
using System.Net;

namespace Vge.Util
{
    /// <summary>
    /// Адрес сервера: IP и необязательный порт
    /// </summary>
    public readonly struct Address
    {
        public readonly string IpAddress;
        public readonly int Port;
        public readonly bool IsPort;

        public readonly bool IsError;

        public Address(string text)
        {
            Port = 0;
            IpAddress = "";
            string host;
            text = text.Trim();
            int colon = text.IndexOf(':');
            IsError = false;

            if (colon >= 0 && colon == text.LastIndexOf(':'))
            {
                IsPort = true;
                host = text.Substring(0, colon);
                string portText = text.Substring(colon + 1);

                if (!int.TryParse(portText, NumberStyles.None, CultureInfo.InvariantCulture, 
                    out int port) || port < 1 || port > 65535)
                {
                    IsError = true;
                }
                else
                {
                    Port = port;
                }
            }
            else
            {
                IsPort = false;
                host = text;
            }

            if (IPAddress.TryParse(host, out IPAddress ip) 
                && host.Split('.').Length == 4)
            {
                IpAddress = ip.ToString();
            }
            else
            {
                IsError = true;
            }
        }
    }
}
