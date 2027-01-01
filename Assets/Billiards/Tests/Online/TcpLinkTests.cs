using System;
using System.Diagnostics;
using System.Net.Sockets;
using System.Threading;
using Billiards.Online;
using NUnit.Framework;

namespace Billiards.Tests.Online
{
    /// <summary>Two links in one program, connected through this computer.</summary>
    public class TcpLinkTests
    {
        private const int Port = 17787;

        [Test]
        public void MessagesArriveCompleteAndInOrderInBothDirections()
        {
            using TcpLink host = TcpLink.Host(Port);
            host.Send(new byte[] { 99 }); // before anybody is there
            using TcpLink guest = TcpLink.Join("127.0.0.1:" + Port);

            for (int i = 1; i <= 200; i++) guest.Send(new byte[i]);
            Assert.That(Next(guest), Is.EqualTo(new byte[] { 99 }));
            for (int i = 1; i <= 200; i++) Assert.That(Next(host).Length, Is.EqualTo(i));
        }

        [Test]
        public void WhenOneLeavesTheOtherNotices()
        {
            using TcpLink host = TcpLink.Host(Port + 1);
            TcpLink guest = TcpLink.Join("127.0.0.1:" + (Port + 1));
            WaitFor(() => host.State == LinkState.Open && guest.State == LinkState.Open);
            guest.Dispose();
            WaitFor(() => host.State == LinkState.Closed);
            Assert.That(host.Problem, Is.Not.Null);
            Assert.That(guest.Problem, Is.Null, "leaving on purpose is no problem");
        }

        [Test]
        public void NobodyHostingIsAProblemAndNotACrash()
        {
            using TcpLink guest = TcpLink.Join("127.0.0.1:" + (Port + 2));
            WaitFor(() => guest.State == LinkState.Closed);
            Assert.That(guest.Problem, Is.Not.Null);
        }

        [Test]
        public void TheSamePortCannotBeHostedTwice()
        {
            using TcpLink first = TcpLink.Host(Port + 3);
            Assert.Throws<SocketException>(() => TcpLink.Host(Port + 3));
        }

        [TestCase("192.168.1.5", "192.168.1.5", TcpLink.DefaultPort)]
        [TestCase(" my-pc:8000 ", "my-pc", 8000)]
        public void AnAddressMayHaveAPort(string typed, string host, int port)
        {
            Assert.That(TcpLink.Split(typed), Is.EqualTo((host, port)));
        }

        private static byte[] Next(TcpLink link)
        {
            byte[] message = null;
            WaitFor(() => link.TryReceive(out message));
            return message;
        }

        private static void WaitFor(Func<bool> condition)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (!condition())
            {
                if (watch.ElapsedMilliseconds > 5000) Assert.Fail("waited too long");
                Thread.Sleep(2);
            }
        }
    }
}
