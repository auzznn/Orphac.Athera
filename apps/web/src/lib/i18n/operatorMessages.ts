import type { SupportedLocale } from "./messages";

export interface OperatorDict {
  shell: {
    eyebrow: string;
    title: string;
    navLabel: string;
    partners: string;
    users: string;
    activity: string;
    account: string;
    profile: string;
    signOut: string;
    signingOut: string;
    signOutError: string;
    internalNotice: string;
    skipToMain: string;
    loading: string;
    unavailable: string;
  };
  common: {
    search: string;
    searchPartners: string;
    searchUsers: string;
    status: string;
    allStatuses: string;
    apply: string;
    clear: string;
    loading: string;
    empty: string;
    retry: string;
    previous: string;
    next: string;
    page: string;
    rows: string;
    yes: string;
    no: string;
    never: string;
    notAvailable: string;
    active: string;
    inactive: string;
    enabled: string;
    disabled: string;
    locked: string;
    statusLabels: Record<string, string>;
    view: string;
    back: string;
    mfaRequiredTitle: string;
    mfaRequiredBody: string;
    forbiddenTitle: string;
    forbiddenBody: string;
    unavailableTitle: string;
  };
  partners: {
    heading: string;
    lead: string;
    code: string;
    name: string;
    entities: string;
    seats: string;
    lastSignIn: string;
    created: string;
    detailHeading: string;
    detailLead: string;
    entitiesHeading: string;
    membersHeading: string;
    invitationsHeading: string;
    entity: string;
    operationalStatus: string;
    member: string;
    email: string;
    membership: string;
    roles: string;
    mfa: string;
    account: string;
    roleTemplate: string;
    expires: string;
    emptyEntities: string;
    emptyMembers: string;
    emptyInvitations: string;
  };
  users: {
    heading: string;
    lead: string;
    user: string;
    email: string;
    workspaces: string;
    operator: string;
    detailHeading: string;
    detailLead: string;
    membershipsHeading: string;
    sessionsHeading: string;
    tenant: string;
    session: string;
    started: string;
    lastSeen: string;
    ipAddress: string;
    device: string;
    lockedOut: string;
    emptyMemberships: string;
    emptySessions: string;
  };
  activity: {
    heading: string;
    lead: string;
    time: string;
    event: string;
    operator: string;
    subject: string;
    tenant: string;
    reason: string;
    empty: string;
    system: string;
    events: Record<string, string>;
  };
  errors: Record<string, string>;
}

const ERRORS_EN: Record<string, string> = {
  operator_forbidden: "This account does not have operator access.",
  operator_mfa_required: "Add multi-factor authentication to this account before using the operator console.",
  partner_not_found: "That partner workspace was not found.",
  user_not_found: "That user was not found.",
  validation_error: "The request is incomplete. Check the filters and try again.",
  invalid_status: "Status must be Active, Suspended, or Archived.",
  unknown: "The operator console could not be loaded. Try again.",
};

const ERRORS_ID: Record<string, string> = {
  operator_forbidden: "Akun ini tidak memiliki akses operator.",
  operator_mfa_required: "Tambahkan autentikasi multi-faktor ke akun ini sebelum memakai konsol operator.",
  partner_not_found: "Workspace mitra tersebut tidak ditemukan.",
  user_not_found: "Pengguna tersebut tidak ditemukan.",
  validation_error: "Permintaan belum lengkap. Periksa filter lalu coba lagi.",
  invalid_status: "Status harus Aktif, Ditangguhkan, atau Diarsipkan.",
  unknown: "Konsol operator tidak dapat dimuat. Coba lagi.",
};

export const OPERATOR_MESSAGES: Record<SupportedLocale, OperatorDict> = {
  "en-US": {
    shell: {
      eyebrow: "Orphac internal",
      title: "Operator console",
      navLabel: "Operator navigation",
      partners: "Partners",
      users: "Users",
      activity: "Activity",
      account: "Account",
      profile: "Security profile",
      signOut: "Sign out",
      signingOut: "Signing out…",
      signOutError: "Sign out could not be completed. Try again.",
      internalNotice: "Internal directory access. Every change is recorded.",
      skipToMain: "Skip to main content",
      loading: "Checking operator access…",
      unavailable: "Operator session unavailable",
    },
    common: {
      search: "Search",
      searchPartners: "Search partner code or name",
      searchUsers: "Search email or name",
      status: "Status",
      allStatuses: "All statuses",
      apply: "Apply",
      clear: "Clear",
      loading: "Loading…",
      empty: "Nothing matches these filters.",
      retry: "Try again",
      previous: "Previous",
      next: "Next",
      page: "Page",
      rows: "rows",
      yes: "Yes",
      no: "No",
      never: "Never",
      notAvailable: "Not available",
      active: "Active",
      inactive: "Inactive",
      enabled: "On",
      disabled: "Off",
      locked: "Locked",
      statusLabels: {
        ACTIVE: "Active",
        SUSPENDED: "Suspended",
        ARCHIVED: "Archived",
        REVOKED: "Revoked",
        DISABLED: "Disabled",
        PENDING: "Pending",
        LIVE: "Live",
        CUTOVER: "Cutover",
      },
      view: "View",
      back: "Back",
      mfaRequiredTitle: "Multi-factor authentication required",
      mfaRequiredBody: "Set up an authenticator or passkey in your security profile, then sign in again before opening the operator console.",
      forbiddenTitle: "Operator access required",
      forbiddenBody: "This console is only for Orphac operator accounts.",
      unavailableTitle: "Operator console unavailable",
    },
    partners: {
      heading: "Partner directory",
      lead: "Read-only view of customer workspaces, seats, entities, members, and pending invitations.",
      code: "Code",
      name: "Partner",
      entities: "Entities",
      seats: "Seats",
      lastSignIn: "Last sign-in",
      created: "Created",
      detailHeading: "Partner detail",
      detailLead: "Workspace metadata only. Business records stay inside the customer workspace.",
      entitiesHeading: "Legal entities",
      membersHeading: "Members",
      invitationsHeading: "Pending invitations",
      entity: "Entity",
      operationalStatus: "Operational status",
      member: "Member",
      email: "Email",
      membership: "Membership",
      roles: "Access summary",
      mfa: "MFA",
      account: "Account",
      roleTemplate: "Role template",
      expires: "Expires",
      emptyEntities: "No legal entities are recorded.",
      emptyMembers: "No members are recorded.",
      emptyInvitations: "No invitations are pending.",
    },
    users: {
      heading: "User directory",
      lead: "Read-only account, membership, and session metadata across customer workspaces.",
      user: "User",
      email: "Email",
      workspaces: "Workspaces",
      operator: "Operator",
      detailHeading: "User detail",
      detailLead: "Account metadata only. Passwords, tickets, tokens, and business records are not exposed.",
      membershipsHeading: "Workspace memberships",
      sessionsHeading: "Live sessions",
      tenant: "Workspace",
      session: "Session",
      started: "Started",
      lastSeen: "Last seen",
      ipAddress: "IP address",
      device: "Device",
      lockedOut: "Locked out",
      emptyMemberships: "This user has no workspace memberships.",
      emptySessions: "This user has no live sessions.",
    },
    activity: {
      heading: "Operator activity",
      lead: "Permanent record of operator account administration.",
      time: "Time",
      event: "Event",
      operator: "Operator",
      subject: "Subject",
      tenant: "Workspace",
      reason: "Reason",
      empty: "No operator activity is recorded.",
      system: "Command line",
      events: {
        OPERATOR_CREATED: "Operator created",
        OPERATOR_DISABLED: "Operator disabled",
      },
    },
    errors: ERRORS_EN,
  },
  "id-ID": {
    shell: {
      eyebrow: "Internal Orphac",
      title: "Konsol operator",
      navLabel: "Navigasi operator",
      partners: "Mitra",
      users: "Pengguna",
      activity: "Aktivitas",
      account: "Akun",
      profile: "Profil keamanan",
      signOut: "Keluar",
      signingOut: "Sedang keluar…",
      signOutError: "Keluar belum berhasil. Coba lagi.",
      internalNotice: "Akses direktori internal. Setiap perubahan dicatat.",
      skipToMain: "Langsung ke konten utama",
      loading: "Memeriksa akses operator…",
      unavailable: "Sesi operator tidak tersedia",
    },
    common: {
      search: "Cari",
      searchPartners: "Cari kode atau nama mitra",
      searchUsers: "Cari email atau nama",
      status: "Status",
      allStatuses: "Semua status",
      apply: "Terapkan",
      clear: "Bersihkan",
      loading: "Memuat…",
      empty: "Tidak ada yang cocok dengan filter ini.",
      retry: "Coba lagi",
      previous: "Sebelumnya",
      next: "Berikutnya",
      page: "Halaman",
      rows: "baris",
      yes: "Ya",
      no: "Tidak",
      never: "Belum pernah",
      notAvailable: "Tidak tersedia",
      active: "Aktif",
      inactive: "Nonaktif",
      enabled: "Aktif",
      disabled: "Nonaktif",
      locked: "Terkunci",
      statusLabels: {
        ACTIVE: "Aktif",
        SUSPENDED: "Ditangguhkan",
        ARCHIVED: "Diarsipkan",
        REVOKED: "Dicabut",
        DISABLED: "Dinonaktifkan",
        PENDING: "Menunggu",
        LIVE: "Beroperasi",
        CUTOVER: "Transisi",
      },
      view: "Lihat",
      back: "Kembali",
      mfaRequiredTitle: "Autentikasi multi-faktor wajib",
      mfaRequiredBody: "Siapkan aplikasi autentikator atau passkey di profil keamanan, lalu masuk kembali sebelum membuka konsol operator.",
      forbiddenTitle: "Perlu akses operator",
      forbiddenBody: "Konsol ini hanya untuk akun operator Orphac.",
      unavailableTitle: "Konsol operator tidak tersedia",
    },
    partners: {
      heading: "Direktori mitra",
      lead: "Tampilan baca-saja workspace pelanggan, kursi, entitas, anggota, dan undangan tertunda.",
      code: "Kode",
      name: "Mitra",
      entities: "Entitas",
      seats: "Kursi",
      lastSignIn: "Masuk terakhir",
      created: "Dibuat",
      detailHeading: "Detail mitra",
      detailLead: "Hanya metadata workspace. Catatan bisnis tetap berada di dalam workspace pelanggan.",
      entitiesHeading: "Entitas hukum",
      membersHeading: "Anggota",
      invitationsHeading: "Undangan tertunda",
      entity: "Entitas",
      operationalStatus: "Status operasional",
      member: "Anggota",
      email: "Email",
      membership: "Keanggotaan",
      roles: "Ringkasan akses",
      mfa: "MFA",
      account: "Akun",
      roleTemplate: "Templat peran",
      expires: "Kedaluwarsa",
      emptyEntities: "Belum ada entitas hukum yang tercatat.",
      emptyMembers: "Belum ada anggota yang tercatat.",
      emptyInvitations: "Tidak ada undangan yang tertunda.",
    },
    users: {
      heading: "Direktori pengguna",
      lead: "Metadata akun, keanggotaan, dan sesi baca-saja di seluruh workspace pelanggan.",
      user: "Pengguna",
      email: "Email",
      workspaces: "Workspace",
      operator: "Operator",
      detailHeading: "Detail pengguna",
      detailLead: "Hanya metadata akun. Kata sandi, tiket, token, dan catatan bisnis tidak ditampilkan.",
      membershipsHeading: "Keanggotaan workspace",
      sessionsHeading: "Sesi aktif",
      tenant: "Workspace",
      session: "Sesi",
      started: "Dimulai",
      lastSeen: "Terakhir terlihat",
      ipAddress: "Alamat IP",
      device: "Perangkat",
      lockedOut: "Terkunci",
      emptyMemberships: "Pengguna ini tidak memiliki keanggotaan workspace.",
      emptySessions: "Pengguna ini tidak memiliki sesi aktif.",
    },
    activity: {
      heading: "Aktivitas operator",
      lead: "Catatan permanen administrasi akun operator.",
      time: "Waktu",
      event: "Peristiwa",
      operator: "Operator",
      subject: "Subjek",
      tenant: "Workspace",
      reason: "Alasan",
      empty: "Belum ada aktivitas operator yang tercatat.",
      system: "Baris perintah",
      events: {
        OPERATOR_CREATED: "Operator dibuat",
        OPERATOR_DISABLED: "Operator dinonaktifkan",
      },
    },
    errors: ERRORS_ID,
  },
};
