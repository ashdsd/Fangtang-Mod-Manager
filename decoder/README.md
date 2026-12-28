# ftkraken

独立的 Windows x64 命令行程序。按 GPL-3.0-or-later 分发，见 COPYING 和 NOTICES.txt。
标准输入先写入小端 u32 目标长度，随后写一个完整的 8C 06 Kraken 压缩块，以 EOF 结束。
压缩前后均最多 65536 字节。标准输出为解压后的字节，成功返回 0。

构建使用 Rust stable x86_64-pc-windows-gnu 和 MinGW-w64 的 dlltool。在当前目录用 PowerShell 执行

    $env:RUSTFLAGS='-C link-self-contained=yes'
    cargo build --release --locked

发布附带的源码包带有 vendor 目录和 .cargo/config.toml，可在上述命令末尾添加 --offline。
工坊通过标准输入和输出调用此程序。构建工坊时从上一级目录执行 dotnet publish，自动重新构建并嵌入该程序。
