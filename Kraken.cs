using static Core;

// Run the embedded decoder in isolation. Only compressed bytes enter the child.
static class Kraken {
    public static byte[] Decode(byte[] bytes,int size){
        if(size is <=0 or >65536 || bytes.Length is <2 or >65536)
            throw new IOException("游戏资源块大小异常");
        var dir=Directory.CreateTempSubdirectory("FangtangKraken-").FullName;
        var exe=Path.Combine(dir,"ftkraken.exe");
        try{
            var image=Resource("ftkraken.exe");
            Write(exe,image);
            using var guard=File.OpenRead(exe);
            if(!SHA256.HashData(guard).SequenceEqual(SHA256.HashData(image)))
                throw new IOException("内置解压器校验失败");
            using var child=Process.Start(new ProcessStartInfo(exe){
                WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,
                RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true
            })??throw new IOException("无法启动内置解压器");
            try{
                using var output=new MemoryStream(size);
                var read=child.StandardOutput.BaseStream.CopyToAsync(output);
                var error=child.StandardError.ReadToEndAsync();
                using(var input=child.StandardInput.BaseStream){
                    input.Write(BitConverter.GetBytes(size));
                    input.Write(bytes);
                }
                if(!child.WaitForExit(15000))throw new IOException("游戏资源解压超时");
                Task.WhenAll(read,error).GetAwaiter().GetResult();
                if(child.ExitCode!=0||output.Length!=size)
                    throw new IOException("游戏资源解压失败，请检查游戏版本和文件完整性。");
                return output.ToArray();
            }finally{
                if(!child.HasExited){child.Kill();child.WaitForExit();}
            }
        }finally{
            File.Delete(exe);
            Directory.Delete(dir);
        }
    }
}
