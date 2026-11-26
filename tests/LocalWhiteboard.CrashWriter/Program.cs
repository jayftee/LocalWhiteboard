using System.Diagnostics;
using System.Globalization;
using LocalWhiteboard.Persistence;

var path = args[0];
var megabytes = int.Parse(args[1], CultureInfo.InvariantCulture);

AtomicFile.Write(path, stream =>
{
    var chunk = new byte[1024 * 1024];
    Array.Fill(chunk, (byte)'N');
    for (var index = 0; index < megabytes; index++)
    {
        stream.Write(chunk);
    }

    stream.Flush();
    Console.Out.WriteLine("written, dying now");
    Console.Out.Flush();
    using var self = Process.GetCurrentProcess();
    self.Kill();
    Thread.Sleep(Timeout.Infinite);
});
