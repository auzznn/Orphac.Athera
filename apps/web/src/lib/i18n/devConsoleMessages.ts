import type { SupportedLocale } from "./messages";

export interface DevConsoleDict {
  heading: string;
  lead: string;
  workspaceLabel: string;
  workspaceHelp: string;
  subscriptionHeading: string;
  subscriptionActive: string;
  subscriptionPaused: string;
  pauseAction: string;
  resumeAction: string;
  pauseTitle: (workspace: string) => string;
  resumeTitle: (workspace: string) => string;
  pauseBody: (workspace: string) => string;
  resumeBody: (workspace: string) => string;
  createHeading: string;
  createLead: string;
  entityLabel: string;
  roleLabel: string;
  aliasLabel: string;
  aliasHelp: string;
  displayNameLabel: string;
  passwordLabel: string;
  passwordHelp: string;
  createIdle: string;
  createBusy: string;
  receiptHeading: string;
  receiptBody: string;
  receiptEmail: string;
  receiptRole: string;
  receiptEntity: string;
  receiptNext: string;
  adminGuidance: string;
  loading: string;
  unavailable: string;
  retry: string;
  noWorkspaceTitle: string;
  noWorkspaceBody: string;
  forbiddenTitle: string;
  forbiddenBody: string;
  scopeLabel: string;
  busySubscription: string;
  pausedCreateBlocked: string;
  roleNames: Record<string, string>;
  errors: Record<string, string>;
}

const ROLE_NAMES_ID: Record<string, string> = {
  PROCUREMENT_OFFICER: "Petugas pengadaan",
  SALES_OFFICER: "Petugas penjualan",
  INVENTORY_CLERK: "Petugas persediaan",
  QUALITY_INSPECTOR: "Inspektur kualitas",
  AP_CLERK: "Petugas utang usaha",
};

const ROLE_NAMES_EN: Record<string, string> = {
  PROCUREMENT_OFFICER: "Procurement officer",
  SALES_OFFICER: "Sales officer",
  INVENTORY_CLERK: "Inventory clerk",
  QUALITY_INSPECTOR: "Quality inspector",
  AP_CLERK: "Accounts payable clerk",
};

const ERRORS_ID: Record<string, string> = {
  dev_console_forbidden: "Akun ini bukan operator pengembangan lokal yang diizinkan.",
  validation_error: "Permintaan belum lengkap. Periksa isian lalu coba lagi.",
  invalid_alias: "Alias harus diawali huruf kecil ASCII dan hanya memuat huruf kecil, angka, atau tanda hubung.",
  invalid_display_name: "Nama tampilan harus 1 sampai 160 karakter.",
  invalid_password: "Kata sandi harus 12 sampai 128 karakter dan memenuhi kebijakan Identity.",
  invalid_role_template: "Pilih peran dasar nonsensitif yang tersedia.",
  duplicate_user: "Login uji dengan alias tersebut sudah ada untuk workspace ini. Pilih alias lain.",
  subscription_paused: "Langganan pengembangan sedang dijeda. Pulihkan dulu sebelum membuat login uji.",
  workspace_not_found: "Workspace pengembangan tidak ditemukan atau berada di luar cakupan operator.",
  entity_not_found: "Entitas pengembangan tidak ditemukan atau tidak aktif.",
  step_up_required: "Aksi ini memerlukan verifikasi ulang. Lengkapi verifikasi lalu kirim ulang.",
  unknown: "Permintaan tidak dapat diselesaikan. Tidak ada perubahan yang diasumsikan; coba lagi.",
};

const ERRORS_EN: Record<string, string> = {
  dev_console_forbidden: "This account is not the allowed local development operator.",
  validation_error: "The request is incomplete. Check the fields and try again.",
  invalid_alias: "Alias must start with a lowercase ASCII letter and contain only lowercase letters, digits, or hyphens.",
  invalid_display_name: "Display name must be 1 to 160 characters.",
  invalid_password: "Password must be 12 to 128 characters and satisfy the Identity policy.",
  invalid_role_template: "Select an available non-sensitive base role.",
  duplicate_user: "A test login with that alias already exists for this workspace. Choose another alias.",
  subscription_paused: "The development subscription is paused. Resume it before creating test logins.",
  workspace_not_found: "The development workspace was not found or is outside operator scope.",
  entity_not_found: "The development entity was not found or is inactive.",
  step_up_required: "This action requires step-up verification. Complete verification, then resubmit.",
  unknown: "The request could not be completed. Assume nothing changed; try again.",
};

export const DEV_CONSOLE_MESSAGES: Record<SupportedLocale, DevConsoleDict> = {
  "id-ID": {
    heading: "Konsol pengembangan lokal",
    lead: "Kendalikan workspace demo sintetis dan buat login uji sekali pakai tanpa membuka administrasi ERP produksi.",
    workspaceLabel: "Workspace aktif",
    workspaceHelp: "Hanya workspace demo NUSA dan SMDR yang menjadi anggota operator yang tersedia.",
    subscriptionHeading: "Langganan pengembangan",
    subscriptionActive: "Aktif — pengguna uji dapat membuka workspace",
    subscriptionPaused: "Dijeda — akses bisnis workspace ditolak",
    pauseAction: "Jeda langganan",
    resumeAction: "Pulihkan langganan",
    pauseTitle: (workspace) => `Jeda ${workspace}?`,
    resumeTitle: (workspace) => `Pulihkan ${workspace}?`,
    pauseBody: (workspace) =>
      `${workspace} akan segera hilang dari direktori dan semua pengguna yang sudah masuk kehilangan akses entitas workspace ini. Hibah tidak dihapus; akses kembali saat langganan dipulihkan. Workspace lain tidak terpengaruh.`,
    resumeBody: (workspace) =>
      `${workspace} akan tersedia lagi untuk anggota yang hibahnya masih aktif. Tidak ada hibah atau data bisnis yang diubah oleh pemulihan ini.`,
    createHeading: "Buat login uji",
    createLead: "Server menurunkan email sintetis dari workspace dan alias. Kata sandi tidak pernah ditampilkan ulang.",
    entityLabel: "Entitas hukum",
    roleLabel: "Peran dasar",
    aliasLabel: "Alias login",
    aliasHelp: "Huruf kecil ASCII, angka, atau tanda hubung; diawali huruf. Email menjadi qa.{workspace}.{alias}@demo.athera.local.",
    displayNameLabel: "Nama tampilan",
    passwordLabel: "Kata sandi awal",
    passwordHelp: "12–128 karakter, memuat huruf besar, huruf kecil, angka, dan karakter nonalfanumerik sesuai kebijakan Identity. Catat terpisah hanya untuk sesi uji lokal.",
    createIdle: "Buat login uji",
    createBusy: "Membuat login…",
    receiptHeading: "Login uji dibuat",
    receiptBody: "Gunakan email ini untuk masuk dari browser atau konteks kedua. Kata sandi tidak ditampilkan di sini.",
    receiptEmail: "Email",
    receiptRole: "Peran",
    receiptEntity: "Entitas",
    receiptNext: "Buka jendela browser kedua atau profil terpisah, masuk dengan email tersebut, lalu verifikasi hanya entitas terpilih yang terlihat.",
    adminGuidance: "Perubahan hibah lanjutan tetap melalui administrator entitas yang berwenang dan alur persetujuan biasa.",
    loading: "Memuat cakupan operator…",
    unavailable: "Konsol pengembangan tidak dapat dimuat.",
    retry: "Coba lagi",
    noWorkspaceTitle: "Tidak ada workspace yang memenuhi syarat",
    noWorkspaceBody: "Operator ini tidak memiliki keanggotaan aktif pada workspace demo yang dikunci atau entitasnya tidak aktif.",
    forbiddenTitle: "Konsol tidak tersedia",
    forbiddenBody: "Halaman ini hanya tersedia untuk operator pengembangan lokal ketika fitur pengembangan diaktifkan.",
    scopeLabel: "Cakupan",
    busySubscription: "Memperbarui langganan…",
    pausedCreateBlocked: "Pulihkan langganan workspace ini untuk membuat login uji.",
    roleNames: ROLE_NAMES_ID,
    errors: ERRORS_ID,
  },
  "en-US": {
    heading: "Local development console",
    lead: "Control synthetic demo workspaces and create disposable test logins without opening production ERP administration.",
    workspaceLabel: "Active workspace",
    workspaceHelp: "Only pinned NUSA and SMDR demo workspaces in the operator membership are available.",
    subscriptionHeading: "Development subscription",
    subscriptionActive: "Active — test users can open the workspace",
    subscriptionPaused: "Paused — workspace business access is denied",
    pauseAction: "Pause subscription",
    resumeAction: "Resume subscription",
    pauseTitle: (workspace) => `Pause ${workspace}?`,
    resumeTitle: (workspace) => `Resume ${workspace}?`,
    pauseBody: (workspace) =>
      `${workspace} will immediately disappear from the directory and already signed-in users will lose entity access in this workspace. Grants are not deleted; access returns when the subscription resumes. Other workspaces are unaffected.`,
    resumeBody: (workspace) =>
      `${workspace} will become available again to members whose grants remain active. This restoration changes no grants or business records.`,
    createHeading: "Create test login",
    createLead: "The server derives the synthetic email from workspace and alias. The password is never shown back.",
    entityLabel: "Legal entity",
    roleLabel: "Base role",
    aliasLabel: "Login alias",
    aliasHelp: "Lowercase ASCII letters, digits, or hyphens; starts with a letter. Email becomes qa.{workspace}.{alias}@demo.athera.local.",
    displayNameLabel: "Display name",
    passwordLabel: "Initial password",
    passwordHelp: "12–128 characters with uppercase, lowercase, digit, and non-alphanumeric characters as required by the Identity policy. Keep it separately only for this local test session.",
    createIdle: "Create test login",
    createBusy: "Creating login…",
    receiptHeading: "Test login created",
    receiptBody: "Use this email to sign in from a second browser or context. The password is not repeated here.",
    receiptEmail: "Email",
    receiptRole: "Role",
    receiptEntity: "Entity",
    receiptNext: "Open a second browser window or separate profile, sign in with that email, then verify only the selected entity is visible.",
    adminGuidance: "Further grant changes remain with an authorized entity administrator through the normal approval flow.",
    loading: "Loading operator scope…",
    unavailable: "The development console could not be loaded.",
    retry: "Try again",
    noWorkspaceTitle: "No eligible workspace",
    noWorkspaceBody: "This operator has no active membership in a pinned demo workspace or its entities are inactive.",
    forbiddenTitle: "Console unavailable",
    forbiddenBody: "This page is available only to the local development operator while the development feature is enabled.",
    scopeLabel: "Scope",
    busySubscription: "Updating subscription…",
    pausedCreateBlocked: "Resume this workspace's subscription to create a test login.",
    roleNames: ROLE_NAMES_EN,
    errors: ERRORS_EN,
  },
};
