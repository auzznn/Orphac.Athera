import type { SupportedLocale } from "./messages";

export interface OperatorDict {
  shell: {
    eyebrow: string;
    title: string;
    navLabel: string;
    partners: string;
    users: string;
    activity: string;
    team: string;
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
  onboarding: {
    newPartner: string;
    heading: string;
    lead: string;
    workspaceSection: string;
    entitySection: string;
    profileSection: string;
    adminSection: string;
    reasonSection: string;
    tenantCode: string;
    tenantName: string;
    entityCode: string;
    entityName: string;
    npwp: string;
    npwpHint: string;
    legalName: string;
    contactName: string;
    contactEmail: string;
    contactPhone: string;
    accountOwner: string;
    accountOwnerNone: string;
    notes: string;
    adminEmail: string;
    adminDisplayName: string;
    reason: string;
    reasonHint: string;
    submit: string;
    submitting: string;
    cancel: string;
    receiptTitle: string;
    receiptBody: string;
    copyLink: string;
    copied: string;
    receiptExpiry: string;
    receiptDone: string;
    fieldRequired: string;
  };
  lifecycle: {
    suspend: string;
    resume: string;
    suspendTitle: string;
    suspendBody: string;
    resumeTitle: string;
    resumeBody: string;
    confirmSuspend: string;
    confirmResume: string;
    reasonLabel: string;
    reasonRequired: string;
    working: string;
    changed: string;
    unchanged: string;
  };
  profileSection: {
    heading: string;
    empty: string;
    edit: string;
    save: string;
    saving: string;
    cancel: string;
    legalName: string;
    contactName: string;
    contactEmail: string;
    contactPhone: string;
    accountOwner: string;
    notes: string;
    reasonLabel: string;
    saved: string;
  };
  addAdmin: {
    action: string;
    title: string;
    body: string;
    email: string;
    displayName: string;
    reasonLabel: string;
    submit: string;
    working: string;
    receiptTitle: string;
    receiptBody: string;
    copyLink: string;
    copied: string;
    done: string;
  };
  userActions: {
    heading: string;
    lead: string;
    deactivate: string;
    reactivate: string;
    revokeSessions: string;
    resetLink: string;
    deactivateTitle: string;
    deactivateBody: string;
    reactivateTitle: string;
    reactivateBody: string;
    revokeTitle: string;
    revokeBody: string;
    resetTitle: string;
    resetBody: string;
    mfaNote: string;
    reasonLabel: string;
    cancel: string;
    working: string;
    confirmDeactivate: string;
    confirmReactivate: string;
    confirmRevoke: string;
    confirmReset: string;
    deactivated: string;
    alreadyInactive: string;
    reactivated: string;
    alreadyActive: string;
    sessionsRevoked: string;
    receiptTitle: string;
    receiptBody: string;
    copyLink: string;
    copied: string;
    done: string;
    operatorAccountNote: string;
  };
  subscription: {
    heading: string;
    currentHeading: string;
    noneRecorded: string;
    plan: string;
    status: string;
    billingCycle: string;
    price: string;
    seatLimit: string;
    unlimitedSeats: string;
    startsOn: string;
    paidThrough: string;
    overdueBadge: string;
    seatsUsage: string;
    seatsOver: string;
    pendingInvites: string;
    recordHeading: string;
    recordLead: string;
    recordSubmit: string;
    recording: string;
    recorded: string;
    reasonLabel: string;
    notesLabel: string;
    historyHeading: string;
    historyEmpty: string;
    version: string;
    recordedBy: string;
    recordedAt: string;
    filterLabel: string;
    filterAll: string;
    filterNone: string;
    filterTrial: string;
    filterActive: string;
    filterOverdue: string;
    filterCancelled: string;
    cycleMonthly: string;
    cycleAnnual: string;
    statusTrial: string;
    statusActive: string;
    statusCancelled: string;
    stepUpBody: string;
  };
  setupAccount: {
    title: string;
    lead: string;
    password: string;
    confirmPassword: string;
    passwordMismatch: string;
    submit: string;
    submitting: string;
    successTitle: string;
    successBody: string;
    signIn: string;
    missingToken: string;
    invalidTitle: string;
    invalidBody: string;
  };
  team: {
    heading: string;
    lead: string;
    name: string;
    email: string;
    role: string;
    status: string;
    mfa: string;
    lastSignIn: string;
    actions: string;
    addOperator: string;
    addHeading: string;
    addLead: string;
    displayName: string;
    roleLabels: Record<string, string>;
    reasonLabel: string;
    submitAdd: string;
    changeRole: string;
    disable: string;
    enable: string;
    sendSetupLink: string;
    requestPromotion: string;
    pendingRequests: string;
    approve: string;
    reject: string;
    cancel: string;
    expiresAt: string;
    requestedBy: string;
    confirmDisableTitle: string;
    confirmDisableBody: string;
    confirmEnableTitle: string;
    confirmEnableBody: string;
    confirmRoleTitle: string;
    confirmRoleBody: string;
    confirmSetupLinkTitle: string;
    confirmSetupLinkBody: string;
    confirmPromotionTitle: string;
    confirmPromotionBody: string;
    receiptTitle: string;
    receiptBody: string;
    copyLink: string;
    copied: string;
    superAdminNote: string;
    selfNote: string;
    emptyRequests: string;
    done: string;
  };
  errors: Record<string, string>;
}

const ERRORS_EN: Record<string, string> = {
  operator_forbidden: "This account does not have operator access.",
  operator_mfa_required: "Add multi-factor authentication to this account before using the operator console.",
  partner_not_found: "That partner workspace was not found.",
  user_not_found: "That user was not found.",
  account_inactive: "This account is deactivated. Reactivate it before issuing a reset link.",
  operator_target_forbidden: "Operator accounts are managed only by the deployment command line.",
  validation_error: "The request is incomplete. Check the filters and try again.",
  invalid_status: "Status must be Active, Suspended, or Archived.",
  partner_code_taken: "That workspace code is already in use. Choose another code.",
  admin_account_exists: "That email already has an account. Use a different email for the first admin.",
  reason_required: "Write a reason for this change.",
  concurrency_conflict: "This profile changed since it was loaded. Reload and try again.",
  entity_has_admin: "This entity already has an administrator.",
  partner_archived: "Archived workspaces cannot be suspended or resumed.",
  setup_link_invalid: "This setup link is invalid, expired, or already used.",
  invalid_password: "The password does not meet the requirements.",
  session_conflict: "Sign out before using a setup link.",
  validation_failed: "Some fields need attention.",
  seat_limit_reached: "This workspace uses all its seats.",
  operator_role_forbidden: "Your operator role does not allow this action.",
  operator_self_action_forbidden: "You cannot do this to your own account.",
  account_exists: "That email already has an account. Operators are always new, dedicated accounts.",
  last_super_admin: "The last active super admin cannot be demoted or disabled.",
  super_admin_approval_required: "A disabled super admin can only return through an approved super admin request.",
  operator_not_found: "That operator was not found.",
  request_not_pending: "That request is no longer pending or has expired.",
  request_already_pending: "A pending super admin request already exists for this operator.",
  request_not_found: "That request was not found.",
  unknown: "The operator console could not be loaded. Try again.",
};

const ERRORS_ID: Record<string, string> = {
  operator_forbidden: "Akun ini tidak memiliki akses operator.",
  operator_mfa_required: "Tambahkan autentikasi multi-faktor ke akun ini sebelum memakai konsol operator.",
  partner_not_found: "Workspace mitra tersebut tidak ditemukan.",
  user_not_found: "Pengguna tersebut tidak ditemukan.",
  account_inactive: "Akun ini dinonaktifkan. Aktifkan kembali sebelum menerbitkan tautan pengaturan ulang.",
  operator_target_forbidden: "Akun operator hanya dikelola melalui baris perintah deployment.",
  validation_error: "Permintaan belum lengkap. Periksa filter lalu coba lagi.",
  invalid_status: "Status harus Aktif, Ditangguhkan, atau Diarsipkan.",
  partner_code_taken: "Kode workspace itu sudah dipakai. Pilih kode lain.",
  admin_account_exists: "Email itu sudah memiliki akun. Gunakan email lain untuk admin pertama.",
  reason_required: "Tuliskan alasan perubahan ini.",
  concurrency_conflict: "Profil ini berubah sejak dimuat. Muat ulang lalu coba lagi.",
  entity_has_admin: "Entitas ini sudah memiliki administrator.",
  partner_archived: "Workspace yang diarsipkan tidak dapat ditangguhkan atau dipulihkan.",
  setup_link_invalid: "Tautan penyiapan ini tidak valid, kedaluwarsa, atau sudah dipakai.",
  invalid_password: "Kata sandi tidak memenuhi persyaratan.",
  session_conflict: "Keluar dulu sebelum memakai tautan penyiapan.",
  validation_failed: "Beberapa isian perlu diperbaiki.",
  seat_limit_reached: "Workspace ini sudah memakai semua kursinya.",
  operator_role_forbidden: "Peran operator Anda tidak mengizinkan tindakan ini.",
  operator_self_action_forbidden: "Anda tidak bisa melakukan ini pada akun sendiri.",
  account_exists: "Email itu sudah memiliki akun. Operator selalu akun baru khusus.",
  last_super_admin: "Super admin aktif terakhir tidak bisa diturunkan atau dinonaktifkan.",
  super_admin_approval_required: "Super admin yang dinonaktifkan hanya bisa kembali melalui pengajuan super admin yang disetujui.",
  operator_not_found: "Operator tersebut tidak ditemukan.",
  request_not_pending: "Pengajuan itu tidak lagi tertunda atau sudah kedaluwarsa.",
  request_already_pending: "Sudah ada pengajuan super admin tertunda untuk operator ini.",
  request_not_found: "Pengajuan tersebut tidak ditemukan.",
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
      team: "Team",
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
        PARTNER_CREATED: "Partner workspace created",
        PARTNER_SUSPENDED: "Partner workspace suspended",
        PARTNER_RESUMED: "Partner workspace resumed",
        PROFILE_UPDATED: "Commercial profile updated",
        ENTITY_ADMIN_ADDED: "Entity administrator added",
      },
    },
    onboarding: {
      newPartner: "New partner",
      heading: "Onboard a partner",
      lead: "Create a customer workspace with its first legal entity and first administrator. Everything is written in one transaction.",
      workspaceSection: "Workspace",
      entitySection: "First legal entity",
      profileSection: "Commercial profile",
      adminSection: "First administrator",
      reasonSection: "Reason",
      tenantCode: "Workspace code",
      tenantName: "Workspace name",
      entityCode: "Entity code",
      entityName: "Entity name",
      npwp: "NPWP",
      npwpHint: "Optional tax number of the legal entity.",
      legalName: "Legal name",
      contactName: "Contact person",
      contactEmail: "Contact email",
      contactPhone: "Contact phone",
      accountOwner: "Account owner",
      accountOwnerNone: "No account owner yet",
      notes: "Notes",
      adminEmail: "Admin email",
      adminDisplayName: "Admin display name",
      reason: "Reason",
      reasonHint: "Recorded permanently with this onboarding.",
      submit: "Create partner workspace",
      submitting: "Creating…",
      cancel: "Cancel",
      receiptTitle: "Workspace created",
      receiptBody: "Send this setup link to the administrator. It is shown only once, cannot be recovered later, and expires in 72 hours.",
      copyLink: "Copy setup link",
      copied: "Copied",
      receiptExpiry: "The link expires 72 hours after creation and stops working once used.",
      receiptDone: "Done",
      fieldRequired: "Required",
    },
    lifecycle: {
      suspend: "Suspend",
      resume: "Resume",
      suspendTitle: "Suspend this workspace?",
      suspendBody: "Members lose access immediately. Their roles and data are kept unchanged, and access returns when the workspace is resumed.",
      resumeTitle: "Resume this workspace?",
      resumeBody: "Members regain access with the same roles they had before suspension.",
      confirmSuspend: "Suspend workspace",
      confirmResume: "Resume workspace",
      reasonLabel: "Reason",
      reasonRequired: "A reason is required.",
      working: "Working…",
      changed: "Workspace status updated.",
      unchanged: "The workspace already had this status; nothing was changed.",
    },
    profileSection: {
      heading: "Commercial profile",
      empty: "No commercial profile is recorded.",
      edit: "Edit profile",
      save: "Save profile",
      saving: "Saving…",
      cancel: "Cancel",
      legalName: "Legal name",
      contactName: "Contact person",
      contactEmail: "Contact email",
      contactPhone: "Contact phone",
      accountOwner: "Account owner",
      notes: "Notes",
      reasonLabel: "Reason",
      saved: "Profile saved.",
    },
    addAdmin: {
      action: "Add admin",
      title: "Add an administrator",
      body: "Only possible while this entity has no active administrator. The new admin receives a setup link.",
      email: "Admin email",
      displayName: "Admin display name",
      reasonLabel: "Reason",
      submit: "Add administrator",
      working: "Working…",
      receiptTitle: "Administrator added",
      receiptBody: "Send this setup link to the administrator. It is shown only once and expires in 72 hours.",
      copyLink: "Copy setup link",
      copied: "Copied",
      done: "Done",
    },
    userActions: {
      heading: "Account actions",
      lead: "Support actions on this account. Each one is recorded with your reason.",
      deactivate: "Deactivate account",
      reactivate: "Reactivate account",
      revokeSessions: "Sign out everywhere",
      resetLink: "Send reset link",
      deactivateTitle: "Deactivate this account?",
      deactivateBody: "The person is signed out of every session immediately and cannot sign in again. Their memberships and permissions stay in place but unusable until you reactivate the account. Any unused setup or reset links stop working.",
      reactivateTitle: "Reactivate this account?",
      reactivateBody: "The person can sign in again with their existing password. Previous sessions stay signed out; nothing else changes.",
      revokeTitle: "Sign this account out everywhere?",
      revokeBody: "Every active session ends immediately, on every device. The account itself stays active and the person can sign in again.",
      resetTitle: "Issue a password reset link?",
      resetBody: "You get a link to pass to the person, shown once. It expires in 24 hours and replaces any earlier unused links. Their multi-factor authenticator is not cleared.",
      mfaNote: "Resetting the password does not remove the person's authenticator app.",
      reasonLabel: "Reason",
      cancel: "Cancel",
      working: "Working…",
      confirmDeactivate: "Deactivate account",
      confirmReactivate: "Reactivate account",
      confirmRevoke: "Sign out everywhere",
      confirmReset: "Issue reset link",
      deactivated: "Account deactivated.",
      alreadyInactive: "The account was already deactivated; nothing changed.",
      reactivated: "Account reactivated.",
      alreadyActive: "The account was already active; nothing changed.",
      sessionsRevoked: "Sessions signed out",
      receiptTitle: "Reset link issued",
      receiptBody: "Pass this link to the account holder. It is shown only once and expires in 24 hours.",
      copyLink: "Copy reset link",
      copied: "Copied",
      done: "Done",
      operatorAccountNote: "This is an operator account. Operator accounts are managed only through the deployment command line, so no actions are available here.",
    },
    subscription: {
      heading: "Subscription",
      currentHeading: "Current terms",
      noneRecorded: "No subscription terms recorded yet.",
      plan: "Plan",
      status: "Status",
      billingCycle: "Billing cycle",
      price: "Price",
      seatLimit: "Seat limit",
      unlimitedSeats: "Unlimited",
      startsOn: "Starts",
      paidThrough: "Paid through",
      overdueBadge: "Overdue",
      seatsUsage: "Seats",
      seatsOver: "over the limit",
      pendingInvites: "pending invitations",
      recordHeading: "Record new terms",
      recordLead: "Recording terms replaces the current version and sets the enforced seat limit. It never removes existing members.",
      recordSubmit: "Record terms",
      recording: "Recording…",
      recorded: "Terms recorded.",
      reasonLabel: "Reason",
      notesLabel: "Notes (optional)",
      historyHeading: "History",
      historyEmpty: "No earlier versions.",
      version: "Version",
      recordedBy: "Recorded by",
      recordedAt: "Recorded",
      filterLabel: "Subscription",
      filterAll: "All subscriptions",
      filterNone: "No subscription",
      filterTrial: "Trial",
      filterActive: "Active",
      filterOverdue: "Overdue",
      filterCancelled: "Cancelled",
      cycleMonthly: "Monthly",
      cycleAnnual: "Annual",
      statusTrial: "Trial",
      statusActive: "Active",
      statusCancelled: "Cancelled",
      stepUpBody: "Confirm your password to record subscription terms.",
    },
    setupAccount: {
      title: "Set up your account",
      lead: "Choose a password to activate your Athera account.",
      password: "Password",
      confirmPassword: "Repeat password",
      passwordMismatch: "The two passwords do not match.",
      submit: "Set password",
      submitting: "Setting password…",
      successTitle: "Your account is ready",
      successBody: "Sign in with your email and new password.",
      signIn: "Go to sign in",
      missingToken: "This page needs the setup link exactly as it was sent to you.",
      invalidTitle: "Link not valid",
      invalidBody: "This setup link is invalid, expired, or already used. Ask your administrator for a new one.",
    },
    team: {
      heading: "Team",
      lead: "Orphac operators, their roles, and super admin approvals. Every change is recorded.",
      name: "Name",
      email: "Email",
      role: "Role",
      status: "Status",
      mfa: "MFA",
      lastSignIn: "Last sign-in",
      actions: "Actions",
      addOperator: "Add operator",
      addHeading: "Add an operator",
      addLead: "Operators are always new, dedicated accounts. Super admin is never granted here; it needs an approved promotion.",
      displayName: "Display name",
      roleLabels: { SALES: "Sales", SUPPORT: "Support", SUPER_ADMIN: "Super admin" },
      reasonLabel: "Reason (recorded)",
      submitAdd: "Create operator",
      changeRole: "Change role",
      disable: "Disable",
      enable: "Enable",
      sendSetupLink: "Send setup link",
      requestPromotion: "Request super admin",
      pendingRequests: "Pending super admin requests",
      approve: "Approve",
      reject: "Reject",
      cancel: "Cancel",
      expiresAt: "Expires",
      requestedBy: "Requested by",
      confirmDisableTitle: "Disable this operator?",
      confirmDisableBody: "They are signed out everywhere immediately and cannot sign in again. Their account and audit history are kept.",
      confirmEnableTitle: "Enable this operator?",
      confirmEnableBody: "They can sign in again. A disabled super admin can only return through an approved super admin request.",
      confirmRoleTitle: "Change this operator's role?",
      confirmRoleBody: "The new role applies immediately. The last active super admin can never be demoted.",
      confirmSetupLinkTitle: "Send a new setup link?",
      confirmSetupLinkBody: "Any earlier unused link stops working. The new link is shown once, valid for 72 hours.",
      confirmPromotionTitle: "Request super admin for this operator?",
      confirmPromotionBody: "A second super admin must approve within 7 days. The requester and the target cannot approve.",
      receiptTitle: "Setup link created",
      receiptBody: "Copy it now and send it through a secure channel. It is shown only once and valid for 72 hours.",
      copyLink: "Copy link",
      copied: "Copied",
      superAdminNote: "Super admin is granted only through an approved promotion request.",
      selfNote: "You cannot change your own account here.",
      emptyRequests: "No pending requests.",
      done: "Done",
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
      team: "Tim",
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
        PARTNER_CREATED: "Workspace mitra dibuat",
        PARTNER_SUSPENDED: "Workspace mitra ditangguhkan",
        PARTNER_RESUMED: "Workspace mitra dipulihkan",
        PROFILE_UPDATED: "Profil komersial diperbarui",
        ENTITY_ADMIN_ADDED: "Administrator entitas ditambahkan",
      },
    },
    onboarding: {
      newPartner: "Mitra baru",
      heading: "Daftarkan mitra",
      lead: "Buat workspace pelanggan dengan entitas hukum pertama dan administrator pertama. Semuanya ditulis dalam satu transaksi.",
      workspaceSection: "Workspace",
      entitySection: "Entitas hukum pertama",
      profileSection: "Profil komersial",
      adminSection: "Administrator pertama",
      reasonSection: "Alasan",
      tenantCode: "Kode workspace",
      tenantName: "Nama workspace",
      entityCode: "Kode entitas",
      entityName: "Nama entitas",
      npwp: "NPWP",
      npwpHint: "Nomor pajak entitas hukum, opsional.",
      legalName: "Nama hukum",
      contactName: "Narahubung",
      contactEmail: "Email narahubung",
      contactPhone: "Telepon narahubung",
      accountOwner: "Pemilik akun",
      accountOwnerNone: "Belum ada pemilik akun",
      notes: "Catatan",
      adminEmail: "Email admin",
      adminDisplayName: "Nama tampilan admin",
      reason: "Alasan",
      reasonHint: "Dicatat permanen bersama pendaftaran ini.",
      submit: "Buat workspace mitra",
      submitting: "Membuat…",
      cancel: "Batal",
      receiptTitle: "Workspace dibuat",
      receiptBody: "Kirim tautan penyiapan ini kepada administrator. Tautan hanya tampil sekali, tidak dapat dipulihkan, dan kedaluwarsa dalam 72 jam.",
      copyLink: "Salin tautan penyiapan",
      copied: "Tersalin",
      receiptExpiry: "Tautan kedaluwarsa 72 jam setelah dibuat dan berhenti berfungsi setelah dipakai.",
      receiptDone: "Selesai",
      fieldRequired: "Wajib",
    },
    lifecycle: {
      suspend: "Tangguhkan",
      resume: "Pulihkan",
      suspendTitle: "Tangguhkan workspace ini?",
      suspendBody: "Anggota langsung kehilangan akses. Peran dan data mereka tidak berubah, dan akses kembali saat workspace dipulihkan.",
      resumeTitle: "Pulihkan workspace ini?",
      resumeBody: "Anggota mendapatkan kembali akses dengan peran yang sama seperti sebelum penangguhan.",
      confirmSuspend: "Tangguhkan workspace",
      confirmResume: "Pulihkan workspace",
      reasonLabel: "Alasan",
      reasonRequired: "Alasan wajib diisi.",
      working: "Memproses…",
      changed: "Status workspace diperbarui.",
      unchanged: "Workspace sudah berstatus ini; tidak ada yang diubah.",
    },
    profileSection: {
      heading: "Profil komersial",
      empty: "Belum ada profil komersial yang tercatat.",
      edit: "Ubah profil",
      save: "Simpan profil",
      saving: "Menyimpan…",
      cancel: "Batal",
      legalName: "Nama hukum",
      contactName: "Narahubung",
      contactEmail: "Email narahubung",
      contactPhone: "Telepon narahubung",
      accountOwner: "Pemilik akun",
      notes: "Catatan",
      reasonLabel: "Alasan",
      saved: "Profil tersimpan.",
    },
    addAdmin: {
      action: "Tambah admin",
      title: "Tambah administrator",
      body: "Hanya mungkin selama entitas ini belum memiliki administrator aktif. Admin baru menerima tautan penyiapan.",
      email: "Email admin",
      displayName: "Nama tampilan admin",
      reasonLabel: "Alasan",
      submit: "Tambah administrator",
      working: "Memproses…",
      receiptTitle: "Administrator ditambahkan",
      receiptBody: "Kirim tautan penyiapan ini kepada administrator. Tautan hanya tampil sekali dan kedaluwarsa dalam 72 jam.",
      copyLink: "Salin tautan penyiapan",
      copied: "Tersalin",
      done: "Selesai",
    },
    userActions: {
      heading: "Tindakan akun",
      lead: "Tindakan dukungan pada akun ini. Setiap tindakan dicatat beserta alasannya.",
      deactivate: "Nonaktifkan akun",
      reactivate: "Aktifkan kembali akun",
      revokeSessions: "Keluarkan dari semua sesi",
      resetLink: "Kirim tautan pengaturan ulang",
      deactivateTitle: "Nonaktifkan akun ini?",
      deactivateBody: "Pengguna langsung dikeluarkan dari semua sesi dan tidak bisa masuk lagi. Keanggotaan dan izinnya tetap ada tetapi tidak dapat dipakai sampai akun diaktifkan kembali. Tautan penyiapan atau pengaturan ulang yang belum dipakai berhenti berlaku.",
      reactivateTitle: "Aktifkan kembali akun ini?",
      reactivateBody: "Pengguna dapat masuk lagi dengan kata sandi yang sama. Sesi sebelumnya tetap berakhir; tidak ada perubahan lain.",
      revokeTitle: "Keluarkan akun ini dari semua sesi?",
      revokeBody: "Semua sesi aktif berakhir seketika, di semua perangkat. Akun itu sendiri tetap aktif dan pengguna dapat masuk lagi.",
      resetTitle: "Terbitkan tautan pengaturan ulang kata sandi?",
      resetBody: "Anda menerima tautan untuk diteruskan kepada pengguna, hanya tampil sekali. Kedaluwarsa dalam 24 jam dan menggantikan tautan sebelumnya yang belum dipakai. Authenticator multi-faktornya tidak dihapus.",
      mfaNote: "Mengatur ulang kata sandi tidak menghapus aplikasi authenticator pengguna.",
      reasonLabel: "Alasan",
      cancel: "Batal",
      working: "Memproses…",
      confirmDeactivate: "Nonaktifkan akun",
      confirmReactivate: "Aktifkan kembali akun",
      confirmRevoke: "Keluarkan dari semua sesi",
      confirmReset: "Terbitkan tautan pengaturan ulang",
      deactivated: "Akun dinonaktifkan.",
      alreadyInactive: "Akun sudah nonaktif; tidak ada perubahan.",
      reactivated: "Akun diaktifkan kembali.",
      alreadyActive: "Akun sudah aktif; tidak ada perubahan.",
      sessionsRevoked: "Sesi dikeluarkan",
      receiptTitle: "Tautan pengaturan ulang diterbitkan",
      receiptBody: "Teruskan tautan ini kepada pemilik akun. Tautan hanya tampil sekali dan kedaluwarsa dalam 24 jam.",
      copyLink: "Salin tautan pengaturan ulang",
      copied: "Tersalin",
      done: "Selesai",
      operatorAccountNote: "Ini akun operator. Akun operator hanya dikelola melalui baris perintah deployment, sehingga tidak ada tindakan yang tersedia di sini.",
    },
    subscription: {
      heading: "Langganan",
      currentHeading: "Ketentuan saat ini",
      noneRecorded: "Belum ada ketentuan langganan yang dicatat.",
      plan: "Paket",
      status: "Status",
      billingCycle: "Siklus tagihan",
      price: "Harga",
      seatLimit: "Batas kursi",
      unlimitedSeats: "Tanpa batas",
      startsOn: "Mulai",
      paidThrough: "Dibayar hingga",
      overdueBadge: "Jatuh tempo",
      seatsUsage: "Kursi",
      seatsOver: "melebihi batas",
      pendingInvites: "undangan tertunda",
      recordHeading: "Catat ketentuan baru",
      recordLead: "Mencatat ketentuan menggantikan versi saat ini dan menetapkan batas kursi yang berlaku. Tindakan ini tidak pernah menghapus anggota yang ada.",
      recordSubmit: "Catat ketentuan",
      recording: "Mencatat…",
      recorded: "Ketentuan tercatat.",
      reasonLabel: "Alasan",
      notesLabel: "Catatan (opsional)",
      historyHeading: "Riwayat",
      historyEmpty: "Belum ada versi sebelumnya.",
      version: "Versi",
      recordedBy: "Dicatat oleh",
      recordedAt: "Dicatat",
      filterLabel: "Langganan",
      filterAll: "Semua langganan",
      filterNone: "Tanpa langganan",
      filterTrial: "Uji coba",
      filterActive: "Aktif",
      filterOverdue: "Jatuh tempo",
      filterCancelled: "Dibatalkan",
      cycleMonthly: "Bulanan",
      cycleAnnual: "Tahunan",
      statusTrial: "Uji coba",
      statusActive: "Aktif",
      statusCancelled: "Dibatalkan",
      stepUpBody: "Konfirmasi kata sandi Anda untuk mencatat ketentuan langganan.",
    },
    setupAccount: {
      title: "Siapkan akun Anda",
      lead: "Pilih kata sandi untuk mengaktifkan akun Athera Anda.",
      password: "Kata sandi",
      confirmPassword: "Ulangi kata sandi",
      passwordMismatch: "Kedua kata sandi tidak sama.",
      submit: "Atur kata sandi",
      submitting: "Mengatur kata sandi…",
      successTitle: "Akun Anda siap",
      successBody: "Masuk dengan email dan kata sandi baru Anda.",
      signIn: "Ke halaman masuk",
      missingToken: "Halaman ini memerlukan tautan penyiapan persis seperti yang dikirimkan kepada Anda.",
      invalidTitle: "Tautan tidak valid",
      invalidBody: "Tautan penyiapan ini tidak valid, kedaluwarsa, atau sudah dipakai. Minta tautan baru kepada administrator Anda.",
    },
    team: {
      heading: "Tim",
      lead: "Operator Orphac, peran mereka, dan persetujuan super admin. Setiap perubahan tercatat.",
      name: "Nama",
      email: "Email",
      role: "Peran",
      status: "Status",
      mfa: "MFA",
      lastSignIn: "Masuk terakhir",
      actions: "Tindakan",
      addOperator: "Tambah operator",
      addHeading: "Tambah operator",
      addLead: "Operator selalu akun baru khusus. Super admin tidak pernah diberikan di sini; perlu promosi yang disetujui.",
      displayName: "Nama tampilan",
      roleLabels: { SALES: "Sales", SUPPORT: "Support", SUPER_ADMIN: "Super admin" },
      reasonLabel: "Alasan (tercatat)",
      submitAdd: "Buat operator",
      changeRole: "Ubah peran",
      disable: "Nonaktifkan",
      enable: "Aktifkan",
      sendSetupLink: "Kirim tautan aktivasi",
      requestPromotion: "Ajukan super admin",
      pendingRequests: "Pengajuan super admin tertunda",
      approve: "Setujui",
      reject: "Tolak",
      cancel: "Batalkan",
      expiresAt: "Kedaluwarsa",
      requestedBy: "Diajukan oleh",
      confirmDisableTitle: "Nonaktifkan operator ini?",
      confirmDisableBody: "Mereka langsung keluar dari semua sesi dan tidak bisa masuk lagi. Akun dan riwayat audit tetap tersimpan.",
      confirmEnableTitle: "Aktifkan operator ini?",
      confirmEnableBody: "Mereka bisa masuk lagi. Super admin yang dinonaktifkan hanya bisa kembali melalui pengajuan super admin yang disetujui.",
      confirmRoleTitle: "Ubah peran operator ini?",
      confirmRoleBody: "Peran baru berlaku segera. Super admin aktif terakhir tidak pernah bisa diturunkan.",
      confirmSetupLinkTitle: "Kirim tautan aktivasi baru?",
      confirmSetupLinkBody: "Tautan lama yang belum dipakai berhenti berfungsi. Tautan baru ditampilkan sekali, berlaku 72 jam.",
      confirmPromotionTitle: "Ajukan super admin untuk operator ini?",
      confirmPromotionBody: "Super admin kedua harus menyetujui dalam 7 hari. Pengaju dan target tidak bisa menyetujui.",
      receiptTitle: "Tautan aktivasi dibuat",
      receiptBody: "Salin sekarang dan kirim lewat saluran aman. Hanya ditampilkan sekali dan berlaku 72 jam.",
      copyLink: "Salin tautan",
      copied: "Tersalin",
      superAdminNote: "Super admin hanya diberikan melalui pengajuan promosi yang disetujui.",
      selfNote: "Anda tidak bisa mengubah akun sendiri di sini.",
      emptyRequests: "Tidak ada pengajuan tertunda.",
      done: "Selesai",
    },
    errors: ERRORS_ID,
  },
};
