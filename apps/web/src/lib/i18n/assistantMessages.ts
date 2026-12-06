import type { SupportedLocale } from "./messages";

export type AssistantMessages = {
  button: string;
  buttonShort: string;
  title: string;
  close: string;
  newConversation: string;
  scopePurchaseOrder: string;
  scopeSalesOrder: string;
  emptyLead: string;
  contextLabel: string;
  suggestionsHeading: string;
  sourcesHeading: string;
  emptyTitleRecord: string;
  emptyTitleEntity: string;
  emptyTitleRecordNoName: string;
  emptyTitleEntityNoName: string;
  copyAnswer: string;
  copied: string;
  followUp: string;
  feedLabel: string;
  feedHint: string;
  messagePosition: string;
  youSaid: string;
  atheraResponded: string;
  messageActions: string;
  copyMessage: string;
  editMessage: string;
  cancelEdit: string;
  saveEdit: string;
  editHint: string;
  scrollToLatest: string;
  draftAwaiting: string;
  examples: string[];
  examplePurchaseOrder: string;
  exampleSalesOrder: string;
  composerLabel: string;
  composerPlaceholder: string;
  send: string;
  stop: string;
  stopped: string;
  stopFailed: string;
  threadFailed: string;
  editFailed: string;
  responseActivity: string;
  secondsUnit: string;
  activityStep: Record<string, string>;
  helpful: string;
  unhelpful: string;
  ratingSaved: string;
  ratingFailed: string;
  conversationVersion: string;
  thisVersion: string;
  earlierVersion: string;
  editedVersion: string;
  working: string;
  evidenceHeading: string;
  footnote: string;
  charsLeft: string;
  askAgain: string;
  errors: Record<"noAccess" | "busy" | "stepLimit" | "unavailable" | "disabled" | "invalid" | "failedTurn", string>;
  recordTypes: Record<string, string>;
  attach: string;
  removeAttachment: string;
  attachmentTooLarge: string;
  attachmentNotPdf: string;
  uploadFailed: string;
  draftTitle: string;
  draftMeta: string;
  draftMetaClean: string;
  reviewDraft: string;
  dismissDraft: string;
  draftSaved: string;
  draftDismissed: string;
  dismissFailed: string;
  reviewTitle: string;
  reviewLead: string;
  openSource: string;
  printedHeading: string;
  printedLabels: Record<"customer" | "orderNumber" | "orderDate" | "requestedDelivery" | "paymentTerms" | "deliverTo" | "currency" | "subtotal" | "tax" | "total", string>;
  taxNote: string;
  proposalWarnings: Record<"customer_unresolved" | "addressed_to_other_company" | "currency_differs" | "totals_mismatch" | "pages_truncated", string>;
  lineFlags: Record<"item_unresolved" | "matched_by_description" | "unit_unresolved" | "quantity_unreadable" | "price_unreadable" | "amount_mismatch", string>;
  candidatesLabel: string;
  alreadySaved: string;
  alreadyDismissed: string;
  proposalUnavailable: string;
};

export const ASSISTANT_MESSAGES: Record<SupportedLocale, AssistantMessages> = {
  "en-US": {
    button: "Ask Athera",
    buttonShort: "Ask",
    title: "Ask Athera",
    close: "Close Ask Athera",
    newConversation: "New conversation",
    scopePurchaseOrder: "Purchase order {number}",
    scopeSalesOrder: "Sales order {number}",
    emptyLead: "I'm your personal assistant for {entity}. I can look into purchasing, stock, sales, supplier bills, payments, invoices, receivables and the ledger, using only the records you can open, and I'll show you which ones I used.",
    contextLabel: "Context",
    suggestionsHeading: "Suggestions",
    sourcesHeading: "Sources",
    emptyTitleRecord: "Hi {name}, need help with {number}?",
    emptyTitleEntity: "Hi {name}, how can I help today?",
    emptyTitleRecordNoName: "Need help with {number}?",
    emptyTitleEntityNoName: "How can I help today?",
    copyAnswer: "Copy answer",
    copied: "Copied",
    followUp: "Ask a follow-up",
    feedLabel: "Chat messages",
    feedHint: "Use the up and down arrow keys to move between messages.",
    messagePosition: "Message {n} of {total}",
    youSaid: "You said: {text}",
    atheraResponded: "Athera responded: {text}",
    messageActions: "Message actions",
    copyMessage: "Copy",
    editMessage: "Edit",
    cancelEdit: "Cancel",
    saveEdit: "Save",
    editHint: "Starts a new conversation version here. You can return to the earlier version.",
    scrollToLatest: "Scroll to latest",
    draftAwaiting: "Awaiting your review",
    examples: [
      "Which purchase orders are still open?",
      "Which sales orders have not been fully dispatched?",
      "Which items have stock on hold or in inspection?",
    ],
    examplePurchaseOrder: "What has been received for this purchase order?",
    exampleSalesOrder: "What is reserved and dispatched for this sales order?",
    composerLabel: "Your question",
    composerPlaceholder: "Ask about a record or a list",
    send: "Send question",
    stop: "Stop response",
    stopped: "Response stopped",
    stopFailed: "Couldn’t stop the response. Try again.",
    threadFailed: "Couldn’t open the conversation. Try again.",
    editFailed: "Couldn’t send the edited question. Try again.",
    responseActivity: "Activity · {seconds} {unit}",
    secondsUnit: "s",
    activityStep: {
      workspace: "Checked workspace",
      attachment: "Requested attachment",
      purchasing: "Looked up purchasing records",
      inventory: "Looked up stock records",
      sales: "Looked up sales records",
      finance: "Looked up financial records",
      record: "Looked up a record",
    },
    helpful: "Helpful response",
    unhelpful: "Unhelpful response",
    ratingSaved: "Feedback saved",
    ratingFailed: "Couldn’t save feedback. Try again.",
    conversationVersion: "Conversation version",
    thisVersion: "This version",
    earlierVersion: "Earlier version",
    editedVersion: "Edited version {number}",
    working: "Athera is preparing a response",
    evidenceHeading: "Records used",
    footnote: "Athera reads only the records you can open. It cannot change anything.",
    charsLeft: "{count} characters left",
    askAgain: "Ask again",
    errors: {
      noAccess: "You no longer have access to Ask Athera in this legal entity. An organization administrator can grant the “Use Ask Athera” permission.",
      busy: "Athera is still answering your previous question. Wait for that answer, then ask again.",
      stepLimit: "This question needed more steps than Athera is allowed to take. Ask about one record or a narrower list.",
      unavailable: "Ask Athera is not available right now. Your records are not affected. Try again in a moment.",
      disabled: "Ask Athera is not set up for this installation.",
      invalid: "Enter a question of up to 4,000 characters.",
      failedTurn: "This question was not answered.",
    },
    recordTypes: {
      PURCHASE_ORDER: "Purchase order",
      SUPPLIER_BILL: "Supplier bill",
      SUPPLIER_PAYMENT: "Supplier payment",
      SUPPLIER_RETURN: "Supplier return",
      CUSTOMER_INVOICE: "Customer invoice",
      JOURNAL: "Journal",
      SALES_ORDER: "Sales order",
      GOODS_RECEIPT: "Dock receipt",
      VALUED_ACCEPTANCE: "Valued acceptance",
      ITEM: "Item",
      PARTNER: "Business partner",
    },
    attach: "Attach a purchase order (PDF)",
    removeAttachment: "Remove {file}",
    attachmentTooLarge: "The file is larger than 5 MB.",
    attachmentNotPdf: "Only PDF files can be attached.",
    uploadFailed: "The file could not be uploaded. Try again.",
    draftTitle: "Draft sales order",
    draftMeta: "{lines} lines · {attention} to check",
    draftMetaClean: "{lines} lines",
    reviewDraft: "Review draft",
    dismissDraft: "Dismiss",
    draftSaved: "Saved as {number}",
    draftDismissed: "Dismissed",
    dismissFailed: "The draft could not be dismissed. Try again.",
    reviewTitle: "Prepared by Ask Athera from {file}",
    reviewLead: "Check every value against the customer's document before you save. Nothing is created until you save.",
    openSource: "Open the customer's document",
    printedHeading: "As printed on the document",
    printedLabels: {
      customer: "Customer",
      orderNumber: "Their order number",
      orderDate: "Order date",
      requestedDelivery: "Requested delivery",
      paymentTerms: "Payment terms",
      deliverTo: "Deliver to",
      currency: "Currency",
      subtotal: "Subtotal",
      tax: "Tax",
      total: "Total",
    },
    taxNote: "Tax codes are not proposed. Choose them on each line.",
    proposalWarnings: {
      customer_unresolved: "The customer could not be matched. Choose the customer.",
      addressed_to_other_company: "The document is addressed to {name}, not to this legal entity.",
      currency_differs: "The document's currency ({currency}) differs from this entity's currency.",
      totals_mismatch: "The lines do not add up to the subtotal printed on the document.",
      pages_truncated: "Only the first pages of the document were read.",
    },
    lineFlags: {
      item_unresolved: "Item not matched. Printed: {printed}. Choose the item.",
      matched_by_description: "Matched by description, not by code. Printed: {printed}. Confirm the item.",
      unit_unresolved: "Unit “{unit}” is not a unit of this item. Choose the unit.",
      quantity_unreadable: "Quantity could not be read with certainty. Printed: {quantity}.",
      price_unreadable: "Unit price could not be read with certainty. Printed: {unitPrice}.",
      amount_mismatch: "Quantity × unit price does not equal the printed amount ({amount}).",
    },
    candidatesLabel: "Possible items",
    alreadySaved: "This draft was already saved as {number}.",
    alreadyDismissed: "This draft was dismissed.",
    proposalUnavailable: "This draft is not available.",
  },
  "id-ID": {
    button: "Tanya Athera",
    buttonShort: "Tanya",
    title: "Tanya Athera",
    close: "Tutup Tanya Athera",
    newConversation: "Percakapan baru",
    scopePurchaseOrder: "Pesanan pembelian {number}",
    scopeSalesOrder: "Pesanan penjualan {number}",
    emptyLead: "Saya asisten pribadi Anda untuk {entity}. Saya bisa menelusuri pembelian, stok, penjualan, tagihan pemasok, pembayaran, faktur, piutang, dan buku besar, hanya dari catatan yang dapat Anda buka, dan saya tunjukkan catatan yang saya gunakan.",
    contextLabel: "Konteks",
    suggestionsHeading: "Saran",
    sourcesHeading: "Sumber",
    emptyTitleRecord: "Hai {name}, perlu bantuan dengan {number}?",
    emptyTitleEntity: "Hai {name}, ada yang bisa saya bantu hari ini?",
    emptyTitleRecordNoName: "Perlu bantuan dengan {number}?",
    emptyTitleEntityNoName: "Ada yang bisa saya bantu hari ini?",
    copyAnswer: "Salin jawaban",
    copied: "Disalin",
    followUp: "Tanya lanjutan",
    feedLabel: "Pesan obrolan",
    feedHint: "Gunakan tombol panah atas dan bawah untuk berpindah antarpesan.",
    messagePosition: "Pesan {n} dari {total}",
    youSaid: "Anda berkata: {text}",
    atheraResponded: "Athera menjawab: {text}",
    messageActions: "Tindakan pesan",
    copyMessage: "Salin",
    editMessage: "Ubah",
    cancelEdit: "Batal",
    saveEdit: "Simpan",
    editHint: "Membuat versi percakapan baru dari pesan ini. Anda dapat kembali ke versi sebelumnya.",
    scrollToLatest: "Gulir ke terbaru",
    draftAwaiting: "Menunggu tinjauan Anda",
    examples: [
      "Pesanan pembelian mana yang masih terbuka?",
      "Pesanan penjualan mana yang belum dikirim seluruhnya?",
      "Barang mana yang stoknya ditahan atau sedang diperiksa?",
    ],
    examplePurchaseOrder: "Apa yang sudah diterima untuk pesanan pembelian ini?",
    exampleSalesOrder: "Berapa yang sudah dicadangkan dan dikirim untuk pesanan penjualan ini?",
    composerLabel: "Pertanyaan Anda",
    composerPlaceholder: "Tanyakan tentang satu catatan atau daftar",
    send: "Kirim pertanyaan",
    stop: "Hentikan jawaban",
    stopped: "Jawaban dihentikan",
    stopFailed: "Jawaban belum dapat dihentikan. Coba lagi.",
    threadFailed: "Percakapan belum dapat dibuka. Coba lagi.",
    editFailed: "Pertanyaan yang diedit belum terkirim. Coba lagi.",
    responseActivity: "Aktivitas · {seconds} {unit}",
    secondsUnit: "dtk",
    activityStep: {
      workspace: "Memeriksa ruang kerja",
      attachment: "Meminta lampiran",
      purchasing: "Mencari catatan pembelian",
      inventory: "Mencari catatan persediaan",
      sales: "Mencari catatan penjualan",
      finance: "Mencari catatan keuangan",
      record: "Mencari catatan",
    },
    helpful: "Jawaban membantu",
    unhelpful: "Jawaban kurang membantu",
    ratingSaved: "Masukan tersimpan",
    ratingFailed: "Masukan belum tersimpan. Coba lagi.",
    conversationVersion: "Versi percakapan",
    thisVersion: "Versi ini",
    earlierVersion: "Versi sebelumnya",
    editedVersion: "Versi edit {number}",
    working: "Athera sedang menyiapkan jawaban",
    evidenceHeading: "Catatan yang digunakan",
    footnote: "Athera hanya membaca catatan yang dapat Anda buka. Athera tidak dapat mengubah apa pun.",
    charsLeft: "Sisa {count} karakter",
    askAgain: "Tanya lagi",
    errors: {
      noAccess: "Anda tidak lagi memiliki akses ke Tanya Athera di entitas hukum ini. Administrator organisasi dapat memberikan izin “Gunakan Tanya Athera”.",
      busy: "Athera masih menjawab pertanyaan Anda sebelumnya. Tunggu jawabannya, lalu tanyakan lagi.",
      stepLimit: "Pertanyaan ini memerlukan langkah lebih banyak daripada yang boleh diambil Athera. Tanyakan tentang satu catatan atau daftar yang lebih sempit.",
      unavailable: "Tanya Athera sedang tidak tersedia. Catatan Anda tidak terpengaruh. Coba lagi sebentar lagi.",
      disabled: "Tanya Athera belum disiapkan untuk instalasi ini.",
      invalid: "Masukkan pertanyaan hingga 4.000 karakter.",
      failedTurn: "Pertanyaan ini tidak terjawab.",
    },
    recordTypes: {
      PURCHASE_ORDER: "Pesanan pembelian",
      SUPPLIER_BILL: "Tagihan pemasok",
      SUPPLIER_PAYMENT: "Pembayaran pemasok",
      SUPPLIER_RETURN: "Retur pemasok",
      CUSTOMER_INVOICE: "Faktur pelanggan",
      JOURNAL: "Jurnal",
      SALES_ORDER: "Pesanan penjualan",
      GOODS_RECEIPT: "Penerimaan dermaga",
      VALUED_ACCEPTANCE: "Penerimaan bernilai",
      ITEM: "Barang",
      PARTNER: "Mitra bisnis",
    },
    attach: "Lampirkan pesanan pembelian (PDF)",
    removeAttachment: "Hapus {file}",
    attachmentTooLarge: "Ukuran berkas lebih dari 5 MB.",
    attachmentNotPdf: "Hanya berkas PDF yang dapat dilampirkan.",
    uploadFailed: "Berkas tidak dapat diunggah. Coba lagi.",
    draftTitle: "Draf pesanan penjualan",
    draftMeta: "{lines} baris · {attention} perlu diperiksa",
    draftMetaClean: "{lines} baris",
    reviewDraft: "Tinjau draf",
    dismissDraft: "Abaikan",
    draftSaved: "Disimpan sebagai {number}",
    draftDismissed: "Diabaikan",
    dismissFailed: "Draf tidak dapat diabaikan. Coba lagi.",
    reviewTitle: "Disiapkan oleh Tanya Athera dari {file}",
    reviewLead: "Periksa setiap nilai dengan dokumen pelanggan sebelum menyimpan. Belum ada yang dibuat sampai Anda menyimpan.",
    openSource: "Buka dokumen pelanggan",
    printedHeading: "Seperti tercetak pada dokumen",
    printedLabels: {
      customer: "Pelanggan",
      orderNumber: "Nomor pesanan mereka",
      orderDate: "Tanggal pesanan",
      requestedDelivery: "Permintaan pengiriman",
      paymentTerms: "Termin pembayaran",
      deliverTo: "Kirim ke",
      currency: "Mata uang",
      subtotal: "Subtotal",
      tax: "Pajak",
      total: "Total",
    },
    taxNote: "Kode pajak tidak diusulkan. Pilih pada setiap baris.",
    proposalWarnings: {
      customer_unresolved: "Pelanggan tidak dapat dicocokkan. Pilih pelanggan.",
      addressed_to_other_company: "Dokumen ditujukan kepada {name}, bukan kepada entitas hukum ini.",
      currency_differs: "Mata uang dokumen ({currency}) berbeda dari mata uang entitas ini.",
      totals_mismatch: "Jumlah baris tidak sama dengan subtotal yang tercetak pada dokumen.",
      pages_truncated: "Hanya halaman pertama dokumen yang dibaca.",
    },
    lineFlags: {
      item_unresolved: "Barang tidak cocok. Tercetak: {printed}. Pilih barang.",
      matched_by_description: "Dicocokkan berdasarkan deskripsi, bukan kode. Tercetak: {printed}. Pastikan barangnya.",
      unit_unresolved: "Satuan “{unit}” bukan satuan barang ini. Pilih satuan.",
      quantity_unreadable: "Kuantitas tidak terbaca dengan pasti. Tercetak: {quantity}.",
      price_unreadable: "Harga satuan tidak terbaca dengan pasti. Tercetak: {unitPrice}.",
      amount_mismatch: "Kuantitas × harga satuan tidak sama dengan jumlah tercetak ({amount}).",
    },
    candidatesLabel: "Kemungkinan barang",
    alreadySaved: "Draf ini sudah disimpan sebagai {number}.",
    alreadyDismissed: "Draf ini sudah diabaikan.",
    proposalUnavailable: "Draf ini tidak tersedia.",
  },
};

export function useAssistantMessages(locale: SupportedLocale): AssistantMessages {
  return ASSISTANT_MESSAGES[locale];
}
