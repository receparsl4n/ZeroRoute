//! Stateless inspection of a single TLSPlaintext handshake record.
//! No I/O, heap, logging or retained pointers. See RFC 8446 §§4.1.2, 5.1.
#![no_std]

struct Cursor<'a>(&'a [u8]);

impl<'a> Cursor<'a> {
    fn take(&mut self, n: usize) -> Option<&'a [u8]> {
        let (head, rest) = self.0.split_at_checked(n)?;
        self.0 = rest;
        Some(head)
    }

    fn short(&mut self) -> Option<usize> {
        let [a, b] = self.take(2)? else {
            return None;
        };
        Some(u16::from_be_bytes([*a, *b]) as usize)
    }

    fn vector(&mut self) -> Option<Cursor<'a>> {
        let n = self.short()?;
        Some(Cursor(self.take(n)?))
    }
}

// Only change a complete, single ClientHello with exactly one matching host_name.
fn position(record: &[u8], host: &[u8], profile: u8) -> Option<usize> {
    let mut r = Cursor(record);
    if !matches!(r.take(3)?, [22, 3, 1..=3]) {
        return None;
    }
    let mut h = r.vector()?;
    if !r.0.is_empty() || h.0.len() > 16384 || h.take(2)? != [1, 0] {
        return None;
    }
    if h.short()? != h.0.len() {
        return None;
    }
    h.take(34)?;
    let sid = *h.take(1)?.first()? as usize;
    if sid > 32 {
        return None;
    }
    h.take(sid)?;
    let suites = h.vector()?.0.len();
    if suites < 2 || suites % 2 != 0 {
        return None;
    }
    let compression = *h.take(1)?.first()? as usize;
    if compression == 0 {
        return None;
    }
    h.take(compression)?;
    let mut extensions = h.vector()?;
    if !h.0.is_empty() {
        return None;
    }
    let mut found = None;
    while !extensions.0.is_empty() {
        let kind = extensions.short()?;
        let mut ext = extensions.vector()?;
        if kind != 0 {
            continue;
        }
        if found.is_some() {
            return None;
        }
        let mut names = ext.vector()?;
        if !ext.0.is_empty() || names.take(1)? != [0] {
            return None;
        }
        let name = names.vector()?.0;
        if !names.0.is_empty() || name.len() < 3 || !name.eq_ignore_ascii_case(host) {
            return None;
        }
        let offset = (name.as_ptr() as usize).wrapping_sub(record.as_ptr() as usize);
        found = Some(match profile {
            1 => offset + name.len() / 2,
            2 => offset + 1,
            3 => 9,
            _ => return None,
        });
    }
    found.filter(|&x| x > 5 && x < record.len())
}

/// Returns a byte offset including the five-byte header. Zero means unchanged.
///
/// # Safety
/// Both pointers must refer to readable, immutable arrays of the supplied sizes
/// for this call. Their ownership stays with the caller.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn zr_split(
    data: *const u8,
    len: usize,
    host: *const u8,
    size: usize,
    profile: u8,
) -> usize {
    if data.is_null() || host.is_null() || !(9..=16389).contains(&len) || !(3..=253).contains(&size)
    {
        return 0;
    }
    let record = unsafe { core::slice::from_raw_parts(data, len) };
    let domain = unsafe { core::slice::from_raw_parts(host, size) };
    position(record, domain, profile).unwrap_or(0)
}
