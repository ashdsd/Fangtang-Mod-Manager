use oozextract::Extractor;
use std::io::{self, Read, Write};

// One independent IoStore block. No game paths or filesystem access.
fn main() -> io::Result<()> {
    let invalid = || io::Error::from(io::ErrorKind::InvalidData);
    let mut input = io::stdin().lock();
    let mut header = [0; 4];
    input.read_exact(&mut header)?;
    let size = u32::from_le_bytes(header) as usize;
    let mut block = Vec::new();
    input.take(65537).read_to_end(&mut block)?;
    if !(1..=65536).contains(&size) || block.len() > 65536 || !block.starts_with(&[0x8c, 6]) {
        return Err(invalid());
    }
    let mut raw = vec![0; size];
    let n = Extractor::new()
        .read_from_slice(&block, &mut raw)
        .map_err(|_| invalid())?;
    if n != size {
        return Err(invalid());
    }
    io::stdout().write_all(&raw)
}
