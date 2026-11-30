using System.Text;
// Dumps EA's Cliloc.enu to a local tab-separated file (number, text) for reference. Never commit the output.
var src = args[0];
var dst = args[1];
var buf = File.ReadAllBytes(src);
var data = buf[3] == 0x8E ? ClassicUO.Utility.BwtDecompress.Decompress(buf) : buf;
using var w = new StreamWriter(dst, false, new UTF8Encoding(false));
var p = 6;
var n = 0;
while (p + 7 <= data.Length)
{
    var number = BitConverter.ToInt32(data, p);
    var len = BitConverter.ToInt16(data, p + 5);
    var text = Encoding.UTF8.GetString(data, p + 7, len).Replace("\t", " ").Replace("\r", " ").Replace("\n", "\\n");
    w.WriteLine($"{number}\t{text}");
    p += 7 + len;
    n++;
}
Console.WriteLine($"{n} lines -> {dst}");
