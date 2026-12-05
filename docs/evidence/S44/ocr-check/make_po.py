import io, random
from reportlab.lib.pagesizes import A4
from reportlab.lib.units import mm
from reportlab.pdfgen import canvas
import pypdfium2 as pdfium
from PIL import Image, ImageFilter

LINES = [
    ("1", "ITM-S09-VALVE-01", "Katup Industri PN16 50mm", "12", "PCS", "95.000", "1.140.000"),
    ("2", "", "Seal silikon hidrolik industrial", "40", "PCS", "82.500", "3.300.000"),
    ("3", "ITM-PKG-001", "Karton Lipat Polos 40x30x25 cm", "3", "BOX", "600.000", "1.800.000"),
]
def build(path):
    c = canvas.Canvas(path, pagesize=A4); w, h = A4
    c.setFont("Helvetica-Bold", 16); c.drawString(20*mm, h-22*mm, "PT Graha Ritel Nusantara")
    c.setFont("Helvetica", 9); c.drawString(20*mm, h-27*mm, "Jl. Jenderal Sudirman Kav. 52, Jakarta Selatan 12190  |  NPWP 01.234.567.8-012.000")
    c.setFont("Helvetica-Bold", 20); c.drawRightString(w-20*mm, h-22*mm, "PURCHASE ORDER")
    c.setFont("Helvetica", 10)
    y = h-42*mm
    for label, value in [("PO No.", "GRN/PO/2026/1207"), ("Tanggal PO", "5 Desember 2026"), ("Tanggal kirim diminta", "19 Desember 2026"), ("Termin pembayaran", "30 hari setelah faktur")]:
        c.drawString(120*mm, y, label); c.drawString(160*mm, y, ": " + value); y -= 5.5*mm
    c.setFont("Helvetica-Bold", 10); c.drawString(20*mm, h-42*mm, "Kepada (Pemasok):"); c.setFont("Helvetica", 10)
    c.drawString(20*mm, h-47.5*mm, "PT Nusantara Distribusi Jakarta")
    c.setFont("Helvetica-Bold", 10); c.drawString(20*mm, h-58*mm, "Kirim ke:"); c.setFont("Helvetica", 10)
    c.drawString(20*mm, h-63.5*mm, "Gudang Distribusi Bekasi Timur Blok C-12")
    y = h-80*mm
    cols = [20, 30, 62, 122, 138, 154, 190]
    c.setFont("Helvetica-Bold", 9)
    for x, t in zip(cols[:6], ["No", "Kode Barang", "Deskripsi", "Qty", "Satuan", "Harga Satuan (Rp)"]): c.drawString(x*mm, y, t)
    c.drawRightString(cols[6]*mm, y, "Jumlah (Rp)"); c.line(20*mm, y-2*mm, 190*mm, y-2*mm)
    c.setFont("Helvetica", 9); y -= 8*mm
    for no, code, desc, qty, uom, price, amount in LINES:
        c.drawString(cols[0]*mm, y, no); c.drawString(cols[1]*mm, y, code); c.drawString(cols[2]*mm, y, desc)
        c.drawString(cols[3]*mm, y, qty); c.drawString(cols[4]*mm, y, uom); c.drawString(cols[5]*mm, y, price); c.drawRightString(cols[6]*mm, y, amount); y -= 7*mm
    c.line(20*mm, y+3*mm, 190*mm, y+3*mm); y -= 3*mm
    for label, value in [("Subtotal", "6.240.000"), ("PPN 11%", "686.400"), ("Total", "6.926.400")]:
        c.setFont("Helvetica-Bold" if label == "Total" else "Helvetica", 10)
        c.drawString(138*mm, y, label); c.drawRightString(190*mm, y, value); y -= 6*mm
    c.setFont("Helvetica", 9); c.drawString(20*mm, y-6*mm, "Catatan: Mohon dikirim dalam satu kali pengiriman. Hubungi Ibu Ratna (021-555-0142) sebelum pengiriman.")
    c.drawString(20*mm, 30*mm, "Disetujui oleh: Andi Pratama, Manajer Pembelian"); c.showPage(); c.save()

def scan(src, dst, png):
    page = pdfium.PdfDocument(src)[0]
    img = page.render(scale=150/72).to_pil().convert("RGB")
    img = img.rotate(1.4, expand=True, fillcolor=(250, 248, 242), resample=Image.BICUBIC).filter(ImageFilter.GaussianBlur(0.6))
    px = img.load(); random.seed(7)
    for _ in range(9000):
        x, y = random.randrange(img.width), random.randrange(img.height); v = random.randrange(150, 235); px[x, y] = (v, v, v)
    buf = io.BytesIO(); img.save(buf, "JPEG", quality=55); img = Image.open(buf); img.save(png)
    img.save(dst, "PDF", resolution=150)

build("customer-po-digital.pdf"); scan("customer-po-digital.pdf", "customer-po-scanned.pdf", "customer-po-scanned.png")
page = pdfium.PdfDocument("customer-po-digital.pdf")[0]
page.render(scale=150/72).to_pil().convert("RGB").save("customer-po-digital.png")
print("text layer chars (digital):", len(page.get_textpage().get_text_range()))
print("text layer chars (scanned):", len(pdfium.PdfDocument("customer-po-scanned.pdf")[0].get_textpage().get_text_range()))
