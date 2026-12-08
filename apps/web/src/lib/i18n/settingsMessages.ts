import type { SupportedLocale } from "./messages";

export interface SettingsDict {
  tabs: { profile: string; authentication: string; sessions: string; activity: string; label: string };
  loading: string;
  loadFailed: string;
  retry: string;
  empty: string;
  stepUpHint: string;
  password: {
    heading: string;
    summary: string;
    current: string;
    next: string;
    confirm: string;
    mismatch: string;
    ackLabel: string;
    submitIdle: string;
    submitBusy: string;
    done: string;
  };
  email: {
    heading: string;
    summary: string;
    newLabel: string;
    requestIdle: string;
    requestBusy: string;
    requested: string;
    confirmLabel: string;
    confirmIdle: string;
    confirmBusy: string;
    confirmed: string;
    revokeLabel: string;
    revokeIdle: string;
    revokeBusy: string;
    revoked: string;
  };
  mfa: {
    heading: string;
    enabled: string;
    disabled: string;
    enrolled: string;
    disableDone: string;
    enrollIdle: string;
    enrollBusy: string;
    sharedKeyLabel: string;
    verifyLabel: string;
    verifyIdle: string;
    verifyBusy: string;
    resetIdle: string;
    resetBusy: string;
    resetHint: string;
    resetConfirmLabel: string;
    resetConfirmIdle: string;
    resetConfirmBusy: string;
    resetDone: string;
    disableTitle: string;
    disableBody: string;
    disableConfirm: string;
    codesIdle: string;
    codesBusy: string;
    codesRotateTitle: string;
    codesRotateBody: string;
    codesTitle: string;
    codesHint: string;
    codesDismiss: string;
  };
  passkeys: {
    heading: string;
    summary: string;
    unsupported: string;
    unconfigured: string;
    addIdle: string;
    addBusy: string;
    nameLabel: string;
    createdLabel: string;
    registered: string;
    deleteTitle: string;
    deleteBody: string;
    deleteConfirm: string;
    deleted: string;
    none: string;
  };
  sessions: {
    heading: string;
    current: string;
    lastSeen: string;
    expires: string;
    ip: string;
    device: string;
    revokeTitle: string;
    revokeBody: string;
    revokeConfirm: string;
    revokeCurrentBody: string;
    revokeOthersTitle: string;
    revokeOthersBody: string;
    revokeOthersConfirm: string;
    none: string;
  };
  activity: {
    heading: string;
    none: string;
    events: Record<string, string>;
  };
  errors: Record<string, string>;
}

const EVENTS_ID: Record<string, string> = {
  SESSION_CREATED: "Sesi masuk dibuat",
  SESSION_REVOKED: "Sesi diakhiri",
  SESSION_REUSE_DETECTED: "Sesi lama terdeteksi dipakai ulang",
  SESSION_CONTEXT_CHANGED: "Konteks sesi berubah",
  LOGIN_FAILED: "Percobaan masuk gagal",
  MFA_FAILED: "Verifikasi MFA gagal",
  MFA_ENROLLED: "Authenticator didaftarkan",
  MFA_RESET: "Authenticator diganti",
  MFA_DISABLED: "MFA dinonaktifkan",
  STEP_UP_SUCCEEDED: "Verifikasi ulang berhasil",
  STEP_UP_FAILED: "Verifikasi ulang gagal",
  PASSKEY_REGISTERED: "Passkey didaftarkan",
  PASSKEY_REVOKED: "Passkey dihapus",
  PASSWORD_CHANGED: "Kata sandi diubah",
  EMAIL_CHANGE_REQUESTED: "Perubahan email diminta",
  EMAIL_CHANGED: "Email masuk diubah",
  EMAIL_CHANGE_REVOKED: "Perubahan email dibatalkan",
  RECOVERY_CODES_GENERATED: "Kode pemulihan baru dibuat",
  ACCOUNT_SETUP_COMPLETED: "Penyiapan akun selesai",
  PASSWORD_RESET_COMPLETED: "Kata sandi diatur ulang",
  DEACTIVATED_BY_ORPHAC: "Akun dinonaktifkan oleh Orphac",
  REACTIVATED_BY_ORPHAC: "Akun diaktifkan kembali oleh Orphac",
  SESSIONS_REVOKED_BY_ORPHAC: "Semua sesi diakhiri oleh Orphac",
  RESET_LINK_ISSUED_BY_ORPHAC: "Tautan pengaturan ulang diterbitkan oleh Orphac",
};

const EVENTS_EN: Record<string, string> = {
  SESSION_CREATED: "Sign-in session created",
  SESSION_REVOKED: "Session signed out",
  SESSION_REUSE_DETECTED: "Reused old session handle detected",
  SESSION_CONTEXT_CHANGED: "Session context changed",
  LOGIN_FAILED: "Failed sign-in attempt",
  MFA_FAILED: "Failed MFA verification",
  MFA_ENROLLED: "Authenticator enrolled",
  MFA_RESET: "Authenticator replaced",
  MFA_DISABLED: "MFA disabled",
  STEP_UP_SUCCEEDED: "Step-up verification succeeded",
  STEP_UP_FAILED: "Step-up verification failed",
  PASSKEY_REGISTERED: "Passkey registered",
  PASSKEY_REVOKED: "Passkey removed",
  PASSWORD_CHANGED: "Password changed",
  EMAIL_CHANGE_REQUESTED: "Email change requested",
  EMAIL_CHANGED: "Sign-in email changed",
  EMAIL_CHANGE_REVOKED: "Email change revoked",
  RECOVERY_CODES_GENERATED: "New recovery codes issued",
  ACCOUNT_SETUP_COMPLETED: "Account setup completed",
  PASSWORD_RESET_COMPLETED: "Password reset completed",
  DEACTIVATED_BY_ORPHAC: "Account deactivated by Orphac",
  REACTIVATED_BY_ORPHAC: "Account reactivated by Orphac",
  SESSIONS_REVOKED_BY_ORPHAC: "All sessions signed out by Orphac",
  RESET_LINK_ISSUED_BY_ORPHAC: "Reset link issued by Orphac",
};

const ERRORS_ID: Record<string, string> = {
  step_up_required: "Aksi ini memerlukan verifikasi ulang. Lengkapi verifikasi lalu coba lagi.",
  password_change_failed: "Kata sandi tidak dapat diubah. Periksa kembali.",
  password_change_rejected: "Isi kata sandi saat ini dan kata sandi baru yang berbeda.",
  email_change_rejected: "Masukkan alamat email baru yang valid dan berbeda.",
  email_change_pending: "Perubahan email sebelumnya masih menunggu konfirmasi atau pembatalan.",
  email_confirm_failed: "Kode konfirmasi tidak valid atau sudah kedaluwarsa.",
  email_revoke_failed: "Kode pembatalan tidak valid atau sudah kedaluwarsa.",
  email_unavailable: "Alamat email tersebut tidak dapat digunakan.",
  mail_unavailable: "Surat konfirmasi tidak dapat dikirim saat ini. Tidak ada yang diubah.",
  mfa_not_enabled: "Authenticator belum didaftarkan pada akun ini.",
  mfa_reset_failed: "Kode penggantian tidak valid atau sudah kedaluwarsa.",
  mfa_disable_failed: "MFA tidak dapat dinonaktifkan saat ini.",
  recovery_codes_failed: "Kode pemulihan baru tidak dapat dibuat saat ini.",
  passkey_not_found: "Passkey tersebut tidak ditemukan pada akun ini.",
  invalid_passkey_id: "Identitas passkey tidak valid.",
  passkey_attestation_failed: "Pendaftaran passkey tidak dapat diverifikasi.",
  credential_conflict: "Perubahan bertentangan dengan data akun yang ada.",
  unauthenticated: "Sesi kedaluwarsa. Silakan masuk kembali.",
  csrf_validation_failed: "Token keamanan formulir kedaluwarsa. Coba lagi.",
  unknown: "Permintaan tidak dapat diproses. Coba lagi sebentar lagi.",
};

const ERRORS_EN: Record<string, string> = {
  step_up_required: "This action needs a fresh verification. Complete it, then try again.",
  password_change_failed: "The password could not be changed. Check it and try again.",
  password_change_rejected: "Enter the current password and a different new password.",
  email_change_rejected: "Enter a valid, different new email address.",
  email_change_pending: "An earlier email change is still awaiting confirmation or veto.",
  email_confirm_failed: "The confirmation code is invalid or expired.",
  email_revoke_failed: "The revocation code is invalid or expired.",
  email_unavailable: "That email address cannot be used.",
  mail_unavailable: "Confirmation mail could not be sent right now. Nothing was changed.",
  mfa_not_enabled: "No authenticator is enrolled on this account.",
  mfa_reset_failed: "The reset code is invalid or expired.",
  mfa_disable_failed: "MFA could not be disabled right now.",
  recovery_codes_failed: "New recovery codes could not be issued right now.",
  passkey_not_found: "No matching passkey exists on this account.",
  invalid_passkey_id: "The passkey identifier is invalid.",
  passkey_attestation_failed: "The passkey registration could not be verified.",
  credential_conflict: "The change conflicts with existing account data.",
  unauthenticated: "Session expired. Please sign in again.",
  csrf_validation_failed: "The form security token expired. Please retry.",
  unknown: "The request could not be processed. Try again shortly.",
};

export const SETTINGS_MESSAGES: Record<SupportedLocale, SettingsDict> = {
  "id-ID": {
    tabs: {
      profile: "Profil",
      authentication: "Autentikasi",
      sessions: "Sesi & perangkat",
      activity: "Aktivitas keamanan",
      label: "Pengaturan akun",
    },
    loading: "Memuat…",
    loadFailed: "Data tidak dapat dimuat.",
    retry: "Coba lagi",
    empty: "Tidak ada data.",
    stepUpHint: "Verifikasi ulang berhasil. Coba lagi tindakan Anda.",
    password: {
      heading: "Kata sandi",
      summary: "Ganti kata sandi akun. Sesi lain akan dikeluarkan.",
      current: "Kata sandi saat ini",
      next: "Kata sandi baru",
      confirm: "Ulangi kata sandi baru",
      mismatch: "Kata sandi baru tidak sama.",
      ackLabel: "Saya mengerti sesi saya di perangkat lain akan dikeluarkan.",
      submitIdle: "Simpan kata sandi",
      submitBusy: "Menyimpan…",
      done: "Kata sandi diperbarui.",
    },
    email: {
      heading: "Email masuk",
      summary:
        "Kode konfirmasi dikirim ke alamat baru dan kode pembatalan ke alamat lama. Masukkan salah satu kode di sini.",
      newLabel: "Alamat email baru",
      requestIdle: "Kirim permintaan perubahan",
      requestBusy: "Mengirim…",
      requested: "Permintaan terkirim. Periksa kedua kotak masuk.",
      confirmLabel: "Kode konfirmasi (dari alamat baru)",
      confirmIdle: "Konfirmasi alamat baru",
      confirmBusy: "Memproses…",
      confirmed: "Alamat email diperbarui.",
      revokeLabel: "Kode pembatalan (dari alamat lama)",
      revokeIdle: "Batalkan perubahan email",
      revokeBusy: "Memproses…",
      revoked: "Perubahan email dibatalkan.",
    },
    mfa: {
      heading: "Authenticator (TOTP)",
      enabled: "Aktif",
      disabled: "Tidak aktif",
      enrolled: "Authenticator diaktifkan.",
      disableDone: "MFA dinonaktifkan.",
      enrollIdle: "Daftarkan authenticator",
      enrollBusy: "Menyiapkan…",
      sharedKeyLabel: "Kunci rahasia (Base32)",
      verifyLabel: "Kode 6 digit",
      verifyIdle: "Verifikasi & aktifkan",
      verifyBusy: "Memverifikasi…",
      resetIdle: "Ganti authenticator",
      resetBusy: "Menyiapkan…",
      resetHint: "Masukkan kode dari kunci baru untuk menyelesaikan penggantian.",
      resetConfirmLabel: "Kode dari kunci baru",
      resetConfirmIdle: "Konfirmasi penggantian",
      resetConfirmBusy: "Memproses…",
      resetDone: "Authenticator diganti.",
      disableTitle: "Nonaktifkan MFA?",
      disableBody:
        "Authenticator dan kode pemulihan akan dihapus dan sesi lain dikeluarkan. Persetujuan yang memerlukan MFA akan ditolak.",
      disableConfirm: "Nonaktifkan MFA",
      codesIdle: "Buat kode pemulihan baru",
      codesBusy: "Membuat…",
      codesRotateTitle: "Buat kode pemulihan baru?",
      codesRotateBody:
        "Semua kode pemulihan yang sudah ada akan berhenti berfungsi segera. Kode baru hanya ditampilkan sekali.",
      codesTitle: "Kode pemulihan baru",
      codesHint:
        "Simpan kode ini di tempat aman — hanya ditampilkan sekali. Kode sebelumnya tidak berlaku lagi.",
      codesDismiss: "Selesai, saya sudah menyimpannya",
    },
    passkeys: {
      heading: "Passkey",
      summary: "Passkey terdaftar dapat dipakai untuk verifikasi ulang.",
      unsupported: "Peramban ini tidak mendukung passkey (WebAuthn).",
      unconfigured: "Passkey belum dikonfigurasi pada server ini.",
      addIdle: "Daftarkan passkey",
      addBusy: "Menunggu passkey…",
      nameLabel: "Nama",
      createdLabel: "Dibuat",
      registered: "Passkey didaftarkan.",
      deleteTitle: "Hapus passkey?",
      deleteBody: "Passkey ini tidak dapat dipakai lagi untuk verifikasi ulang.",
      deleteConfirm: "Hapus passkey",
      deleted: "Passkey dihapus.",
      none: "Belum ada passkey terdaftar.",
    },
    sessions: {
      heading: "Sesi aktif",
      current: "Perangkat ini",
      lastSeen: "Terakhir aktif",
      expires: "Berakhir",
      ip: "Alamat IP",
      device: "Perangkat",
      revokeTitle: "Akhiri sesi ini?",
      revokeBody: "Sesi tersebut akan langsung dikeluarkan.",
      revokeCurrentBody: "Ini sesi Anda saat ini — Anda akan dikeluarkan dan harus masuk kembali.",
      revokeConfirm: "Akhiri sesi",
      revokeOthersTitle: "Akhiri semua sesi lain?",
      revokeOthersBody: "Semua sesi selain perangkat ini akan langsung dikeluarkan.",
      revokeOthersConfirm: "Akhiri sesi lain",
      none: "Tidak ada sesi aktif lain.",
    },
    activity: {
      heading: "Aktivitas keamanan terakhir",
      none: "Belum ada aktivitas tercatat.",
      events: EVENTS_ID,
    },
    errors: ERRORS_ID,
  },
  "en-US": {
    tabs: {
      profile: "Profile",
      authentication: "Authentication",
      sessions: "Sessions & Devices",
      activity: "Security Activity",
      label: "Account settings",
    },
    loading: "Loading…",
    loadFailed: "Could not load data.",
    retry: "Retry",
    empty: "Nothing to show.",
    stepUpHint: "Verification succeeded. Try your action again.",
    password: {
      heading: "Password",
      summary: "Change the account password. Other sessions are signed out.",
      current: "Current password",
      next: "New password",
      confirm: "Repeat new password",
      mismatch: "The new passwords do not match.",
      ackLabel: "I understand my sessions on other devices will be signed out.",
      submitIdle: "Save password",
      submitBusy: "Saving…",
      done: "Password updated.",
    },
    email: {
      heading: "Sign-in email",
      summary:
        "A confirmation code is sent to the new address and a revocation code to the old one. Enter either code here.",
      newLabel: "New email address",
      requestIdle: "Request email change",
      requestBusy: "Sending…",
      requested: "Request sent. Check both inboxes.",
      confirmLabel: "Confirmation code (from the new address)",
      confirmIdle: "Confirm new address",
      confirmBusy: "Processing…",
      confirmed: "Email address updated.",
      revokeLabel: "Revocation code (from the old address)",
      revokeIdle: "Cancel email change",
      revokeBusy: "Processing…",
      revoked: "Email change cancelled.",
    },
    mfa: {
      heading: "Authenticator (TOTP)",
      enabled: "Enabled",
      disabled: "Disabled",
      enrolled: "Authenticator enabled.",
      disableDone: "MFA disabled.",
      enrollIdle: "Enroll authenticator",
      enrollBusy: "Preparing…",
      sharedKeyLabel: "Shared secret (Base32)",
      verifyLabel: "6-digit code",
      verifyIdle: "Verify & enable",
      verifyBusy: "Verifying…",
      resetIdle: "Replace authenticator",
      resetBusy: "Preparing…",
      resetHint: "Enter a code from the new key to complete the replacement.",
      resetConfirmLabel: "Code from the new key",
      resetConfirmIdle: "Confirm replacement",
      resetConfirmBusy: "Processing…",
      resetDone: "Authenticator replaced.",
      disableTitle: "Disable MFA?",
      disableBody:
        "The authenticator and recovery codes will be removed and other sessions signed out. Approvals that require MFA will be denied.",
      disableConfirm: "Disable MFA",
      codesIdle: "Issue new recovery codes",
      codesBusy: "Issuing…",
      codesRotateTitle: "Issue new recovery codes?",
      codesRotateBody:
        "Every existing recovery code stops working immediately. The new codes are shown only once.",
      codesTitle: "New recovery codes",
      codesHint: "Store these somewhere safe — they are shown only once. Previous codes stop working.",
      codesDismiss: "Done, I stored them",
    },
    passkeys: {
      heading: "Passkeys",
      summary: "Registered passkeys can prove step-up verification.",
      unsupported: "This browser does not support passkeys (WebAuthn).",
      unconfigured: "Passkeys are not configured on this server.",
      addIdle: "Register a passkey",
      addBusy: "Waiting for passkey…",
      nameLabel: "Name",
      createdLabel: "Created",
      registered: "Passkey registered.",
      deleteTitle: "Remove this passkey?",
      deleteBody: "It will no longer work for step-up verification.",
      deleteConfirm: "Remove passkey",
      deleted: "Passkey removed.",
      none: "No passkeys registered yet.",
    },
    sessions: {
      heading: "Active sessions",
      current: "This device",
      lastSeen: "Last active",
      expires: "Expires",
      ip: "IP address",
      device: "Device",
      revokeTitle: "End this session?",
      revokeBody: "That session is signed out immediately.",
      revokeCurrentBody: "This is your current session — you will be signed out and must sign in again.",
      revokeConfirm: "End session",
      revokeOthersTitle: "End all other sessions?",
      revokeOthersBody: "Every session except this device is signed out immediately.",
      revokeOthersConfirm: "End other sessions",
      none: "No other active sessions.",
    },
    activity: {
      heading: "Recent security activity",
      none: "No recorded activity yet.",
      events: EVENTS_EN,
    },
    errors: ERRORS_EN,
  },
};
