import type { SupportedLocale } from "./messages";

export type AssistantMessages = {
  button: string;
  title: string;
  close: string;
  newConversation: string;
  scopePurchaseOrder: string;
  scopeSalesOrder: string;
  emptyLead: string;
  examples: string[];
  examplePurchaseOrder: string;
  exampleSalesOrder: string;
  composerLabel: string;
  composerPlaceholder: string;
  send: string;
  working: string;
  evidenceHeading: string;
  footnote: string;
  charsLeft: string;
  askAgain: string;
  errors: Record<"noAccess" | "busy" | "stepLimit" | "unavailable" | "disabled" | "invalid" | "failedTurn", string>;
  recordTypes: Record<string, string>;
};

export const ASSISTANT_MESSAGES: Record<SupportedLocale, AssistantMessages> = {
  "en-US": {
    button: "Ask Athera",
    title: "Ask Athera",
    close: "Close Ask Athera",
    newConversation: "New conversation",
    scopePurchaseOrder: "Purchase order {number}",
    scopeSalesOrder: "Sales order {number}",
    emptyLead: "Ask about purchase orders, receipts, stock, sales orders and deliveries in {entity}. I answer from the records you can open and show which ones I used.",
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
    working: "Athera is reading records",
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
      SALES_ORDER: "Sales order",
      GOODS_RECEIPT: "Dock receipt",
      VALUED_ACCEPTANCE: "Valued acceptance",
      ITEM: "Item",
      PARTNER: "Business partner",
    },
  },
  "id-ID": {
    button: "Tanya Athera",
    title: "Tanya Athera",
    close: "Tutup Tanya Athera",
    newConversation: "Percakapan baru",
    scopePurchaseOrder: "Pesanan pembelian {number}",
    scopeSalesOrder: "Pesanan penjualan {number}",
    emptyLead: "Tanyakan tentang pesanan pembelian, penerimaan barang, stok, pesanan penjualan, dan pengiriman di {entity}. Saya menjawab dari catatan yang dapat Anda buka dan menunjukkan catatan yang saya gunakan.",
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
    working: "Athera sedang membaca catatan",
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
      SALES_ORDER: "Pesanan penjualan",
      GOODS_RECEIPT: "Penerimaan dermaga",
      VALUED_ACCEPTANCE: "Penerimaan bernilai",
      ITEM: "Barang",
      PARTNER: "Mitra bisnis",
    },
  },
};

export function useAssistantMessages(locale: SupportedLocale): AssistantMessages {
  return ASSISTANT_MESSAGES[locale];
}
