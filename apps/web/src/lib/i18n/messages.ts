export type SupportedLocale = "id-ID" | "en-US";

export interface Dictionary {
  appName: string;
  envLabel: string;
  localeLabel: string;
  profile: {
    title: string;
    identity: string;
    language: string;
    languageScope: string;
    switchLanguage: string;
    applyLanguage: string;
    theme: string;
    themeScope: string;
    switchTheme: string;
    applyTheme: string;
    themeLight: string;
    themeDark: string;
    cancel: string;
    signOutTitle: string;
    signOutBody: string;
  };
  notFound: {
    title: string;
    body: string;
    home: string;
  };
  login: {
    heading: string;
    subtitle: string;
    emailLabel: string;
    emailPlaceholder: string;
    passwordLabel: string;
    rememberLabel: string;
    submitIdle: string;
    submitBusy: string;
    showPassword: string;
    hidePassword: string;
    mfaChallengeBody: string;
    mfaCodeLabel: string;
    mfaCodePlaceholder: string;
    mfaMethodTotp: string;
    mfaMethodRecovery: string;
    mfaRecoveryLabel: string;
    mfaRecoveryPlaceholder: string;
    mfaSubmitIdle: string;
    mfaSubmitBusy: string;
    mfaBackToPassword: string;
    securityNoteTitle: string;
    securityPoints: string[];
    demoHintTitle: string;
    demoHintBody: string;
    errors: Record<string, string>;
  };
  shell: {
    skipToMain: string;
    scopeUnboundBadge: string;
    scopeCompactBadge: string;
    scopeUnboundHint: string;
    scopeBoundHint: string;
    selectScope: string;
    switchScopeLabel: string;
    scopeMenuHeading: string;
    openDirectoryLink: string;
    activeTag: string;
    signOut: string;
    signingOut: string;
    logoutError: string;
    navTitle: string;
    openMenu: string;
    closeMenu: string;
    navItems: {
      overview: string;
      workspaces: string;
      invitations: string;
      partners: string;
      catalog: string;
      approvals: string;
      procurement: string;
      receiving: string;
      returns: string;
      inventory: string;
      payables: string;
      payments: string;
      sales: string;
      fulfillment: string;
      billing: string;
      receivables: string;
      finance: string;
      reports: string;
      documents: string;
      admin: string;
    };
    lockedSuffix: string;
    permittedSuffix: string;
    navGroups: {
      purchasing: string;
      sales: string;
      finance: string;
    };
    collapseNav: string;
    expandNav: string;
    breadcrumbLabel: string;
    modulePlannedHint: string;
    sessionHeading: string;
    sessionLead: string;
    recordCardTitle: string;
    fieldUser: string;
    fieldEmail: string;
    fieldLocale: string;
    fieldLastLogin: string;
    fieldWorkspaceStatus: string;
    workspaceAccessActive: string;
    fieldAuthorizedCount: string;
    fieldMfaStatus: string;
    boundaryTitle: string;
    boundaryBody: string;
    nextStepHeading: string;
    nextStepBodyActive: string;
    nextStepBodyEmpty: string;
    openDirectoryCta: string;
    loadingSession: string;
    errorHeading: string;
    errorRetry: string;
    errorBackToLogin: string;
    search: {
      trigger: string;
      label: string;
      tooltip: string;
      groupPages: string;
      groupEntities: string;
      empty: string;
      hints: string;
    };
    entityMenuHeading: string;
    settings: string;
  };
  stepUp: {
    title: string;
    description: string;
    passwordTab: string;
    totpTab: string;
    passkeyTab: string;
    passkeyHint: string;
    passwordLabel: string;
    codeLabel: string;
    codePlaceholder: string;
    submitIdle: string;
    submitBusy: string;
    cancel: string;
    close: string;
    successBody: string;
    retryHint: string;
    errors: Record<string, string>;
  };
  mfa: {
    cardTitle: string;
    enabledBadge: string;
    disabledBadge: string;
    description: string;
    setupButton: string;
    setupBusy: string;
    sharedKeyLabel: string;
    codeLabel: string;
    codePlaceholder: string;
    verifyButton: string;
    verifyBusy: string;
    verifiedNotice: string;
    codeRequiredError: string;
  };
  invitations: {
    heading: string;
    lead: string;
    cardTitle: string;
    tokenLabel: string;
    tokenPlaceholder: string;
    submitButton: string;
    submitBusy: string;
    successTitle: string;
    successBody: string;
    enterGrantedEntity: string;
    tokenRequiredError: string;
    errors: Record<string, string>;
  };
  workspaces: {
    heading: string;
    lead: string;
    tenantCountLabel: string;
    entityCountLabel: string;
    colCode: string;
    colName: string;
    colEntity: string;
    colNpwp: string;
    colFiscal: string;
    colFiscalProfile: string;
    colGrants: string;
    colAction: string;
    enterWorkspace: string;
    activeStatus: string;
    noNpwp: string;
    emptyTitle: string;
    emptyBody: string;
    emptyIdentityRef: string;
    emptyGuidanceTitle: string;
    emptyGuidanceStep1: string;
    emptyGuidanceStep2: string;
    openInvitationCta: string;
    devConsoleCta: string;
  };
  entitySheet: {
    backToDirectory: string;
    contextCardTitle: string;
    fieldTenant: string;
    fieldEntityCode: string;
    fieldEntityName: string;
    fieldNpwp: string;
    fieldCurrency: string;
    fieldCountryTz: string;
    fieldEvaluatedAt: string;
    permissionsCardTitle: string;
    colModule: string;
    colPermission: string;
    colReadiness: string;
    availableState: string;
    permittedPlannedState: string;
    notGrantedState: string;
    loadingEntity: string;
    unavailableTitle: string;
    unavailableBody: string;
    forbiddenTitle: string;
    forbiddenBody: string;
    returnWorkspaces: string;
    moduleNames: Record<string, string>;
  };
  approvals: {
    heading: string;
    lead: string;
    requestCardTitle: string;
    policyLabel: string;
    policyLabels: Record<string, string>;
    permissionLabel: string;
    reasonLabel: string;
    reasonPlaceholder: string;
    submitButton: string;
    submitBusy: string;
    casesCardTitle: string;
    emptyCases: string;
    colCase: string;
    colRequester: string;
    colPolicy: string;
    colStatus: string;
    colDecisionAction: string;
    statusPending: string;
    statusApproved: string;
    statusRejected: string;
    selfApprovalNotice: string;
    mfaRequiredTag: string;
    reasonRequiredError: string;
    decisionReasonPlaceholder: string;
    decisionReasonRequired: string;
    mfaEnrollPrompt: string;
    mfaEnrollLink: string;
    decidedPrefix: string;
    approveButton: string;
    rejectButton: string;
    decidingBusy: string;
    errors: Record<string, string>;
  };
  admin: {
    heading: string;
    lead: string;
    outboxCardTitle: string;
    outboxPending: string;
    outboxProcessed: string;
    outboxFailed: string;
    dispatchOutboxButton: string;
    dispatchBusy: string;
    membersCardTitle: string;
    colMember: string;
    colMembershipState: string;
    colGrants: string;
    colMemberActions: string;
    addPermissionLabel: string;
    grantButton: string;
    suspendButton: string;
    revokeButton: string;
    mfaActiveTag: string;
    mfaOffTag: string;
    selfLockedHint: string;
    statusLabels: Record<string, string>;
    inviteCardTitle: string;
    inviteEmailLabel: string;
    inviteEmailPlaceholder: string;
    inviteEmailRequiredError: string;
    inviteRoleLabel: string;
    inviteExpiryLabel: string;
    createInviteButton: string;
    createInviteBusy: string;
    tokenCreatedTitle: string;
    tokenCreatedNote: string;
    copyTokenButton: string;
    copiedTokenLabel: string;
    openRedeemLink: string;
    revokeInviteButton: string;
    colInviteEmail: string;
    colInviteRole: string;
    colInviteStatus: string;
    colInviteExpiry: string;
    colInviteAction: string;
    auditCardTitle: string;
    colAuditTime: string;
    colAuditEvent: string;
    colAuditActor: string;
    colAuditSummary: string;
    emptyAudit: string;
    errors: Record<string, string>;
  };
  partners: {
    heading: string;
    lead: string;
    backToEntity: string;
    readOnlyNotice: string;
    od07MetadataNotice: string;
    filterCardTitle: string;
    searchLabel: string;
    searchPlaceholder: string;
    roleFilterLabel: string;
    roleFilterAll: string;
    roleFilterSupplier: string;
    roleFilterCustomer: string;
    statusFilterLabel: string;
    statusFilterAll: string;
    eligibleOnlyLabel: string;
    createCardTitle: string;
    codeLabel: string;
    codePlaceholder: string;
    legalNameLabel: string;
    legalNamePlaceholder: string;
    displayNameLabel: string;
    displayNamePlaceholder: string;
    rolesLabel: string;
    roleSupplierCheck: string;
    roleCustomerCheck: string;
    npwpLabel: string;
    npwpPlaceholder: string;
    pkpLabel: string;
    scopeModeLabel: string;
    createButton: string;
    createBusy: string;
    listCardTitle: string;
    emptyList: string;
    colCodeName: string;
    colRoles: string;
    colScopeTax: string;
    colEligibility: string;
    colStatusAction: string;
    inspectButton: string;
    viewDetailsButton: string;
    roleBothBadge: string;
    roleSupplierBadge: string;
    roleCustomerBadge: string;
    supplierEligibleTag: string;
    customerEligibleTag: string;
    ineligibleTag: string;
    detailCardTitle: string;
    deactivateButton: string;
    activateButton: string;
    scopeAllOption: string;
    scopeRestrictedOption: string;
    updateScopeLabel: string;
    updateScopeButton: string;
    contactsTitle: string;
    emptyContacts: string;
    contactNameLabel: string;
    contactNamePlaceholder: string;
    contactRoleLabel: string;
    contactEmailLabel: string;
    contactEmailPlaceholder: string;
    contactPhoneLabel: string;
    contactPhonePlaceholder: string;
    contactPrimaryLabel: string;
    addContactButton: string;
    addContactBusy: string;
    profileTitle: string;
    profileSupplierCheck: string;
    profileCustomerCheck: string;
    profileTermsLabel: string;
    profileNotesLabel: string;
    profileNotesPlaceholder: string;
    saveProfileButton: string;
    saveProfileBusy: string;
    statusLabels: Record<string, string>;
    scopeLabels: Record<string, string>;
    pkpLabels: Record<string, string>;
    contactRoleLabels: Record<string, string>;
    validation: {
      codeRequired: string;
      legalNameRequired: string;
      roleRequired: string;
      contactNameRequired: string;
      profileTermsInvalid: string;
    };
    errors: Record<string, string>;
  };
  catalog: {
    heading: string;
    lead: string;
    backToEntity: string;
    readOnlyNotice: string;
    uomCardTitle: string;
    uomCodeLabel: string;
    uomCodePlaceholder: string;
    uomNameLabel: string;
    uomNamePlaceholder: string;
    uomScaleLabel: string;
    createUomButton: string;
    createUomBusy: string;
    scaleDiscreteHint: string;
    createItemCardTitle: string;
    itemCodeLabel: string;
    itemCodePlaceholder: string;
    itemNameLabel: string;
    itemNamePlaceholder: string;
    itemKindLabel: string;
    baseUomLabel: string;
    purchaseUomLabel: string;
    salesUomLabel: string;
    scopeModeLabel: string;
    createItemButton: string;
    createItemBusy: string;
    filterCardTitle: string;
    searchLabel: string;
    searchPlaceholder: string;
    kindFilterLabel: string;
    kindFilterAll: string;
    statusFilterLabel: string;
    statusFilterAll: string;
    eligibleOnlyLabel: string;
    listCardTitle: string;
    emptyList: string;
    colItem: string;
    colKind: string;
    colUoms: string;
    colEligibility: string;
    colAction: string;
    inspectButton: string;
    viewItemButton: string;
    purchaseEligibleTag: string;
    salesEligibleTag: string;
    ineligibleTag: string;
    detailCardTitle: string;
    deactivateButton: string;
    activateButton: string;
    toggleScopeButton: string;
    conversionsTitle: string;
    baseImplicitNote: string;
    emptyConversions: string;
    convUomLabel: string;
    convFactorLabel: string;
    convFactorPlaceholder: string;
    addConvButton: string;
    addConvBusy: string;
    converterTitle: string;
    converterUomLabel: string;
    converterQtyLabel: string;
    converterQtyPlaceholder: string;
    convertButton: string;
    convertBusy: string;
    convertResultLabel: string;
    convertRoundTripLabel: string;
    policyTitle: string;
    policyPurchaseCheck: string;
    policySalesCheck: string;
    policyNotesLabel: string;
    policyNotesPlaceholder: string;
    savePolicyButton: string;
    savePolicyBusy: string;
    statusLabels: Record<string, string>;
    kindLabels: Record<string, string>;
    lotPolicyLabel: string;
    lotPolicyLabels: Record<string, string>;
    updateLotPolicyButton: string;
    costingMethodLabel: string;
    costingMovingAverage: string;
    costingFifo: string;
    costingStandard: string;
    costingMethodLocked: string;
    applyCostingMethod: string;
    scopeLabels: Record<string, string>;
    validation: {
      uomCodeRequired: string;
      uomNameRequired: string;
      itemCodeRequired: string;
      itemNameRequired: string;
      factorInvalid: string;
      quantityInvalid: string;
    };
    errors: Record<string, string>;
  };
  finance: {
    heading: string;
    lead: string;
    backToEntity: string;
    readOnlyNotice: string;
    governanceNotice: string;
    errorBlockedAccount: string;
    tabJournals: string;
    tabCoaMappings: string;
    tabPeriodsTax: string;
    composerTitle: string;
    draftBadge: string;
    postingDateLabel: string;
    sourceKeyLabel: string;
    sourceKeyPlaceholder: string;
    memoLabel: string;
    memoPlaceholder: string;
    lineAccountLabel: string;
    lineDescLabel: string;
    lineDescPlaceholder: string;
    lineDebitLabel: string;
    lineCreditLabel: string;
    addLineButton: string;
    removeLineLabel: string;
    totalDebitLabel: string;
    totalCreditLabel: string;
    deltaLabel: string;
    balancedTag: string;
    unbalancedTag: string;
    postJournalButton: string;
    postJournalBusy: string;
    ledgerTitle: string;
    searchPlaceholder: string;
    periodFilterAll: string;
    kindFilterAll: string;
    emptyJournals: string;
    colJournalNumber: string;
    colDatePeriod: string;
    colDescriptionSource: string;
    colDebitCredit: string;
    colStateAction: string;
    linesUnitLabel: string;
    postedBadge: string;
    reversedBadge: string;
    reversalEntryBadge: string;
    manageButton: string;
    viewOnlyButton: string;
    detailTitle: string;
    sourceTraceLabel: string;
    payloadHashLabel: string;
    viewOriginalJournalButton: string;
    viewReversalJournalButton: string;
    colLineAccount: string;
    colLineMemo: string;
    colLineDebit: string;
    colLineCredit: string;
    reverseSectionTitle: string;
    reverseDateLabel: string;
    reverseReasonLabel: string;
    reverseReasonPlaceholder: string;
    reverseButton: string;
    reverseBusy: string;
    coaTitle: string;
    addAccountTitle: string;
    accountCodeLabel: string;
    accountNameLabel: string;
    accountTypeLabel: string;
    accountCategoryLabel: string;
    parentAccountLabel: string;
    noParentOption: string;
    allowPostingCheck: string;
    controlAccountCheck: string;
    createAccountButton: string;
    createAccountBusy: string;
    headerGroupTag: string;
    postableTag: string;
    controlTag: string;
    deactivateAccountButton: string;
    activateAccountButton: string;
    mappingsTitle: string;
    colPurpose: string;
    colMappedAccount: string;
    colMappingAction: string;
    saveMappingButton: string;
    periodsTitle: string;
    addPeriodTitle: string;
    periodCodeLabel: string;
    fiscalYearLabel: string;
    periodNumberLabel: string;
    startDateLabel: string;
    endDateLabel: string;
    createPeriodButton: string;
    createPeriodBusy: string;
    periodCloseStripTitle: string;
    dateRangeMobileLabel: string;
    closePeriodNoteLabel: string;
    closePeriodNotePlaceholder: string;
    closePeriodButton: string;
    lockPeriodButton: string;
    taxCodesTitle: string;
    addTaxCodeTitle: string;
    taxCodeLabel: string;
    taxNameLabel: string;
    taxFamilyLabel: string;
    taxDirectionLabel: string;
    taxTreatmentLabel: string;
    nominalRateLabel: string;
    dppNumeratorLabel: string;
    dppDenominatorLabel: string;
    effectiveFromLabel: string;
    taxAccountLabel: string;
    noAccountOption: string;
    requiresEvidenceCheck: string;
    requiresNpwpCheck: string;
    taxNoteLabel: string;
    createTaxButton: string;
    createTaxBusy: string;
    taxPreviewTitle: string;
    selectTaxCodeOption: string;
    taxPreviewCodeLabel: string;
    taxPreviewAmountLabel: string;
    taxPreviewDateLabel: string;
    taxPreviewNpwpCheck: string;
    taxPreviewEvidenceCheck: string;
    taxPreviewButton: string;
    taxPreviewBusy: string;
    taxPreviewBaseLabel: string;
    taxPreviewTaxLabel: string;
    taxPreviewRateLabel: string;
    taxPreviewBlockedLabel: string;
    periodStatusLabels: Record<string, string>;
    accountTypeLabels: Record<string, string>;
    accountCategoryLabels: Record<string, string>;
    normalBalanceLabels: Record<string, string>;
    mappingPurposeLabels: Record<string, string>;
    taxFamilyLabels: Record<string, string>;
    taxDirectionLabels: Record<string, string>;
    taxTreatmentLabels: Record<string, string>;
    taxReviewLabels: Record<string, string>;
    journalRequests: Record<string, string>;
    fiscalYears: Record<string, string>;
    validation: {
      memoRequired: string;
      sourceKeyRequired: string;
      postingDateRequired: string;
      accountCodeRequired: string;
      accountNameRequired: string;
      periodCodeRequired: string;
      periodYearInvalid: string;
      periodNumberInvalid: string;
      periodDatesInvalid: string;
      taxCodeRequired: string;
      taxNameRequired: string;
      taxRateInvalid: string;
      taxDppInvalid: string;
      taxEffDateRequired: string;
      taxPreviewAmountInvalid: string;
      reversalDateRequired: string;
      reversalReasonRequired: string;
    };
    errors: Record<string, string>;
  };
  procurement: {
    pageTitle: string;
    backToOverview: string;
    loadErrorTitle: string;
    retryButton: string;
    readOnlyBanner: string;
    governanceNotice: string;
    tabListLabel: string;
    tabs: {
      list: string;
      editor: string;
    };
    searchPlaceholder: string;
    allStatusesOption: string;
    poListHeading: string;
    emptyList: string;
    colPoNumber: string;
    colSupplier: string;
    colDates: string;
    colRevision: string;
    colTotals: string;
    colStatus: string;
    colAction: string;
    orderDateShort: string;
    expectedDateShort: string;
    revisionPrefix: string;
    openDraftBadge: string;
    openQtySuffix: string;
    manageActionButton: string;
    pendingSelfActionButton: string;
    reviewActionButton: string;
    readOnlyActionButton: string;
    selectPoPrompt: string;
    detailHeadingPrefix: string;
    snapshotHashLabel: string;
    destinationLabel: string;
    termsLabel: string;
    termsDaysSuffix: string;
    toleranceLabel: string;
    createdByLabel: string;
    submittedByLabel: string;
    decidedByLabel: string;
    changeReasonLabel: string;
    notesLabel: string;
    commitmentHeading: string;
    orderedBaseLabel: string;
    acceptedBaseLabel: string;
    remainingOpenLabel: string;
    receivingProgressLabel: string;
    downstreamRefsLabel: string;
    revisionHistoryLabel: string;
    frozenBadge: string;
    editableBadge: string;
    lineTableHeading: string;
    colLineNo: string;
    colItem: string;
    colQtyUom: string;
    colBaseConversion: string;
    colUnitPrice: string;
    colTax: string;
    colLineTotal: string;
    subtotalLabel: string;
    ppnTotalLabel: string;
    whtTotalLabel: string;
    grandTotalLabel: string;
    diffHeading: string;
    diffHeaderTitle: string;
    diffLinesTitle: string;
    diffTotalDeltaLabel: string;
    diffBaseQtyDeltaLabel: string;
    diffNoHeaderChanges: string;
    colDiffLineKey: string;
    colDiffChange: string;
    colDiffPrevious: string;
    colDiffCurrent: string;
    colDiffSubtotal: string;
    stickyBarHeading: string;
    selfApprovalBlockedBanner: string;
    pendingApprovalNote: string;
    decisionReasonLabel: string;
    decisionReasonPlaceholder: string;
    approveRevisionButton: string;
    approveRevisionBusy: string;
    rejectRevisionButton: string;
    rejectRevisionBusy: string;
    editDraftButton: string;
    submitRevisionButton: string;
    submitRevisionBusy: string;
    amendmentHeading: string;
    amendmentReasonLabel: string;
    amendmentReasonPlaceholder: string;
    createAmendmentButton: string;
    createAmendmentBusy: string;
    shortCloseHeading: string;
    closeReasonLabel: string;
    closeReasonPlaceholder: string;
    shortCloseButton: string;
    shortCloseBusy: string;
    cancelPoHeading: string;
    cancelReasonLabel: string;
    cancelReasonPlaceholder: string;
    cancelPoButton: string;
    cancelPoBusy: string;
    cancelBlockedNote: string;
    terminalPoControlNote: string;
    editorCreateTitle: string;
    editorEditDraftTitle: string;
    supplierLabel: string;
    selectSupplierOption: string;
    orderDateLabel: string;
    expectedDateLabel: string;
    destinationInputLabel: string;
    destinationPlaceholder: string;
    termsInputLabel: string;
    toleranceSelectLabel: string;
    editorNotesLabel: string;
    editorNotesPlaceholder: string;
    editorChangeReasonLabel: string;
    editorChangeReasonPlaceholder: string;
    linesSectionHeading: string;
    addLineButton: string;
    removeLineButton: string;
    lineItemLabel: string;
    selectItemOption: string;
    lineUomLabel: string;
    lineQtyLabel: string;
    linePriceLabel: string;
    lineTaxLabel: string;
    noTaxOption: string;
    lineDescLabel: string;
    lineDescPlaceholder: string;
    linePreviewBasePrefix: string;
    linePreviewTaxPrefix: string;
    od01NoticeLine: string;
    saveDraftOnlyButton: string;
    saveAndSubmitButton: string;
    editorBusy: string;
    cancelEditorButton: string;
    poStatusLabels: Record<string, string>;
    revisionStatusLabels: Record<string, string>;
    receivingProgressLabels: Record<string, string>;
    diffChangeLabels: Record<string, string>;
    headerFieldLabels: Record<string, string>;
    itemKindLabels: Record<string, string>;
    validation: {
      supplierRequired: string;
      orderDateRequired: string;
      expectedDateBeforeOrder: string;
      destinationRequired: string;
      paymentTermsInvalid: string;
      linesRequired: string;
      lineItemRequired: string;
      lineQtyInvalid: string;
      linePriceInvalid: string;
      decisionReasonRequired: string;
      amendmentReasonRequired: string;
      closeReasonRequired: string;
      cancelReasonRequired: string;
    };
    errors: Record<string, string>;
  };
  receiving: {
    pageTitle: string;
    backToOverview: string;
    loadErrorTitle: string;
    retryButton: string;
    readOnlyBanner: string;
    gateOneZeroValuationBanner: string;
    od01PolicyBanner: string;
    tabListLabel: string;
    tabs: {
      ledger: string;
      arrival: string;
    };
    stats: {
      totalReceipts: string;
      deliveredBase: string;
      heldBase: string;
      releasedBase: string;
      rejectedBase: string;
      linkedGlJournals: string;
    };
    filterSearchLabel: string;
    filterSearchPlaceholder: string;
    filterStatusLabel: string;
    allStatusesOption: string;
    refreshButton: string;
    registerCardTitle: string;
    emptyLedgerTitle: string;
    emptyLedgerBody: string;
    colReceipt: string;
    colPoAndSupplier: string;
    colStationAndDate: string;
    colQuantities: string;
    colStatus: string;
    colAction: string;
    openDetailButton: string;
    activeDetailButton: string;
    arrivalCardTitle: string;
    arrivalNoEligiblePosTitle: string;
    arrivalNoEligiblePosBody: string;
    arrivalOpenPoModuleHint: string;
    poSelectorLabel: string;
    poSelectorPlaceholder: string;
    deliveryNoteLabel: string;
    deliveryNotePlaceholder: string;
    receivedDateLabel: string;
    receivingStationLabel: string;
    receivingStationPlaceholder: string;
    vehicleRefLabel: string;
    vehicleRefPlaceholder: string;
    documentRefLabel: string;
    documentRefPlaceholder: string;
    arrivalNotesLabel: string;
    arrivalNotesPlaceholder: string;
    arrivalLinesHeading: string;
    colPoLine: string;
    colOrderedRemaining: string;
    colDeliveredQty: string;
    colArrivalFlags: string;
    deliveredQtyPlaceholder: string;
    uomSelectLabel: string;
    flagForInspectionLabel: string;
    discrepancyReasonLabel: string;
    discrepancyNotesPlaceholder: string;
    conditionEvidencePlaceholder: string;
    arrivalConvertedBasePrefix: string;
    arrivalOd01ExcessPreview: string;
    submitArrivalButton: string;
    submitArrivalBusy: string;
    arrivalSuccessPrefix: string;
    arrivalReplaySuffix: string;
    detailCardTitle: string;
    loadingDetail: string;
    selectReceiptPromptTitle: string;
    selectReceiptPromptBody: string;
    fieldReceiptNumber: string;
    fieldPoRef: string;
    fieldSupplier: string;
    fieldDeliveryNote: string;
    fieldStation: string;
    fieldVehicleRef: string;
    fieldDocumentRef: string;
    fieldFinancialPosting: string;
    noGlPostingBadge: string;
    fieldReceivedBy: string;
    fieldLineCustody: string;
    colCustodyLine: string;
    colBaseSplit: string;
    colValuedAccepted: string;
    colOd01Excess: string;
    dockCheckFormHeading: string;
    dockCheckReadOnlyNote: string;
    conservationFormulaLabel: string;
    conservationBalancedTag: string;
    conservationMismatchTag: string;
    od01CapLabel: string;
    excessDeliveryLabel: string;
    od01CapExceededTag: string;
    presetReleaseWithinCap: string;
    presetHoldAll: string;
    presetRejectAll: string;
    pendingQtyLabel: string;
    heldQtyLabel: string;
    releasedQtyLabel: string;
    rejectedQtyLabel: string;
    inspectionNotesLabel: string;
    inspectionNotesPlaceholder: string;
    evidenceRefLabel: string;
    evidenceRefPlaceholder: string;
    submitDockCheckButton: string;
    submitDockCheckBusy: string;
    dockCheckSuccessBanner: string;
    historyCardTitle: string;
    emptyHistoryBody: string;
    colCheckedAt: string;
    colTransition: string;
    colSplitSnapshot: string;
    colReasonAndActor: string;
    receiptStatusLabels: Record<string, string>;
    custodyStatusLabels: Record<string, string>;
    discrepancyReasonLabels: Record<string, string>;
    defaultReceivingStation: string;
    hashPrefix: string;
    remainingCapPrefix: string;
    capPrefix: string;
    discrepancyNotesLabel: string;
    conditionEvidenceLabel: string;
    splitCodes: {
      delivered: string;
      pending: string;
      held: string;
      released: string;
      rejected: string;
    };
    stockStatusLabels: Record<string, string>;
    gate2: {
      sectionTitle: string;
      od04Notice: string;
      readOnlyPermissionNote: string;
      acceptanceDateLabel: string;
      stockStatusLabel: string;
      notesLabel: string;
      notesPlaceholder: string;
      colItem: string;
      colReleasedRemaining: string;
      colAcceptQty: string;
      previewButton: string;
      previewBusy: string;
      confirmButton: string;
      confirmBusy: string;
      previewStaleNotice: string;
      previewCardTitle: string;
      colPrevCost: string;
      colProjectedCost: string;
      colAcceptedAmt: string;
      journalPreviewTitle: string;
      sideLabels: Record<string, string>;
      blockedHeading: string;
      successPrefix: string;
      replaySuffix: string;
      openInventoryLink: string;
      linkedSectionTitle: string;
      emptyLinked: string;
      colAcceptanceRef: string;
      colLinkedRefs: string;
      colAcceptedTotal: string;
      gate1GlBadgePrefix: string;
      glBadgePrefix: string;
      locationLabel: string;
      locationAutoOption: string;
      lotNumberLabel: string;
      lotNumberPlaceholder: string;
      lotRequiredBadge: string;
      lotDisabledNote: string;
      expiryDateLabel: string;
    };
    validation: {
      poRequired: string;
      deliveryNoteRequired: string;
      receivedDateRequired: string;
      stationRequired: string;
      arrivalLinesRequired: string;
      invalidQtyFormat: string;
      conservationMismatch: string;
      discrepancyReasonRequired: string;
      acceptanceLinesRequired: string;
    };
    errors: Record<string, string>;
  };
  inventory: {
    pageTitle: string;
    backToOverview: string;
    loadErrorTitle: string;
    retryButton: string;
    od04PolicyBanner: string;
    od10PolicyBanner: string;
    tabListLabel: string;
    tabs: {
      positions: string;
      inspections: string;
      accruals: string;
      movements: string;
    };
    stats: {
      stockedItemsWithBalance: string;
      carryingValueTotal: string;
      openGrniTotal: string;
      restrictedItemCount: string;
    };
    filterSearchLabel: string;
    filterSearchPlaceholder: string;
    filterStatusLabel: string;
    allStockStatuses: string;
    refreshButton: string;
    positionsCardTitle: string;
    emptyPositionsTitle: string;
    emptyPositionsBody: string;
    colItem: string;
    colBuckets: string;
    colValuedQty: string;
    colMovingAverageCost: string;
    colPoolStatus: string;
    colAction: string;
    inspectLedgerButton: string;
    activeLedgerButton: string;
    bucketCodes: {
      unrestricted: string;
      qi: string;
      blocked: string;
      available: string;
    };
    poolStatusLabels: Record<string, string>;
    stockStatusLabels: Record<string, string>;
    accrualStatusLabels: Record<string, string>;
    movementTypeLabels: Record<string, string>;
    entryTypeLabels: Record<string, string>;
    accrualsCardTitle: string;
    emptyAccrualsTitle: string;
    emptyAccrualsBody: string;
    colAccrualRef: string;
    colSourceChain: string;
    colSupplier: string;
    colOpenVsAccrued: string;
    colAccrualStatus: string;
    movementsCardTitle: string;
    emptyMovementsTitle: string;
    emptyMovementsBody: string;
    colMovementRef: string;
    colMovementType: string;
    colMovementQtyVal: string;
    colMovementActor: string;
    ledgerCardTitle: string;
    loadingLedger: string;
    selectItemPrompt: string;
    emptyLedgerEntries: string;
    colLedgerSeq: string;
    colLedgerSource: string;
    colLedgerDelta: string;
    colLedgerBeforeAfterCost: string;
    colLedgerCarrying: string;
    openReceivingLink: string;
    zoneTypeLabels: Record<string, string>;
    lotPolicyLabels: Record<string, string>;
    inspectionStatusLabels: Record<string, string>;
    reservationStatusLabels: Record<string, string>;
    reservationSourceLabels: Record<string, string>;
    qualityReasonLabels: Record<string, string>;
    inspectionsTab: {
      cardTitle: string;
      emptyTitle: string;
      emptyBody: string;
      colInspectionRef: string;
      colSourceLot: string;
      colQuantities: string;
      colStatusAction: string;
      openItemButton: string;
      releasedPrefix: string;
      blockedPrefix: string;
      pendingPrefix: string;
    };
    detailSheet: {
      sectionTitle: string;
      loadingDetail: string;
      selectPrompt: string;
      reconciledBadge: string;
      unreconciledBadge: string;
      lotPolicyPrefix: string;
      metricTotalValued: string;
      metricUnrestricted: string;
      metricQualityInspection: string;
      metricBlocked: string;
      metricReserved: string;
      metricAvailable: string;
      subTabOperations: string;
      subTabTimeline: string;
      balancesTitle: string;
      emptyBalances: string;
      colLocationZone: string;
      colLotExpiry: string;
      colStockStatus: string;
      colOnHandReservedAvailable: string;
      operationsTitle: string;
      qualityReadOnlyNotice: string;
      warehouseManageReadOnlyNotice: string;
      dispositionCardTitle: string;
      inspectionSelectLabel: string;
      releaseQtyLabel: string;
      releaseLocationLabel: string;
      blockQtyLabel: string;
      blockLocationLabel: string;
      reasonCodeLabel: string;
      evidenceRefLabel: string;
      notesLabel: string;
      submitDispositionBusy: string;
      submitDispositionButton: string;
      dispositionSuccessPrefix: string;
      invalidDispositionQtyError: string;
      invalidPositiveQtyError: string;
      noPendingInspections: string;
      transferCardTitle: string;
      sourceBalanceLabel: string;
      emptyMovableBalancesOption: string;
      targetLocationLabel: string;
      emptyTransferTargetOption: string;
      transferQtyLabel: string;
      postingDateLabel: string;
      submitTransferBusy: string;
      submitTransferButton: string;
      transferSuccessPrefix: string;
      statusTransitionCardTitle: string;
      fromStatusLabel: string;
      toStatusLabel: string;
      fromLocationLabel: string;
      toLocationLabel: string;
      statusQtyLabel: string;
      submitStatusBusy: string;
      submitStatusButton: string;
      statusSuccessPrefix: string;
      reservationCardTitle: string;
      resLocationLabel: string;
      emptyReserveBalanceOption: string;
      resLotLabel: string;
      resSourceTypeLabel: string;
      resSourceDocLabel: string;
      resQtyLabel: string;
      resNotesLabel: string;
      submitReserveBusy: string;
      submitReserveButton: string;
      reserveSuccessPrefix: string;
      reservationsTableTitle: string;
      emptyReservations: string;
      releaseQtyPlaceholder: string;
      releaseButton: string;
      releaseAllButton: string;
      releaseBusy: string;
      colResRef: string;
      colResSource: string;
      colResQty: string;
      colResStatus: string;
      warehouseToggleLabel: string;
      warehouseCodeLabel: string;
      warehouseNameLabel: string;
      createWarehouseButton: string;
      warehouseSelectLabel: string;
      locationCodeLabel: string;
      locationNameLabel: string;
      zoneTypeLabel: string;
      defaultReceivingLabel: string;
      createLocationButton: string;
      createBusy: string;
      warehouseCreatedMsg: string;
      locationCreatedMsg: string;
      timelineTitle: string;
      emptyTimeline: string;
      colTimelineRef: string;
      colTimelineLocationLot: string;
      colTimelineDelta: string;
      colTimelineCost: string;
      issueCardTitle: string;
      issueHint: string;
      issueSourceLabel: string;
      issueLocationLabel: string;
      issueQtyLabel: string;
      issueNotesLabel: string;
      issueSubmitButton: string;
      issueSubmitBusy: string;
      issueSuccessPrefix: string;
      issueLotSelectLabel: string;
      noLotOption: string;
      emptyIssueBalanceOption: string;
    };
    errors: Record<string, string>;
  };
  payables: {
    pageTitle: string;
    backToOverview: string;
    loadErrorTitle: string;
    retryButton: string;
    accessDeniedTitle: string;
    accessDeniedBody: string;
    readOnlyBanner: string;
    od03GovernanceTitle: string;
    od03GovernanceBody: string;
    od08GovernanceBody: string;
    od07TaxDisclaimer: string;
    tabListLabel: string;
    tabs: {
      bills: string;
      grniQueue: string;
      subledger: string;
      policyTax: string;
    };
    stats: {
      openPayableLiability: string;
      openGrniPool: string;
      pendingApprovalBills: string;
      blockedPayables: string;
    };
    refreshButton: string;
    newBillButton: string;
    filterSearchLabel: string;
    filterSearchPlaceholder: string;
    billsCardTitle: string;
    emptyBillsTitle: string;
    emptyBillsBody: string;
    grniQueueCardTitle: string;
    emptyGrniTitle: string;
    emptyGrniBody: string;
    subledgerCardTitle: string;
    emptyPayablesTitle: string;
    emptyPayablesBody: string;
    priceAdjustmentsTitle: string;
    emptyPriceAdjustments: string;
    policySectionTitle: string;
    exactMatchPolicyLabel: string;
    taxTableTitle: string;
    createBillAction: string;
    composer: {
      titleNew: string;
      titleEditPrefix: string;
      cancelButton: string;
      poSelectLabel: string;
      emptyPoOption: string;
      accrualLineSelectLabel: string;
      emptyAccrualOption: string;
      billTypeLabel: string;
      vendorInvoiceLabel: string;
      taxInvoiceLabel: string;
      withholdingSlipLabel: string;
      invoiceDateLabel: string;
      dueDateLabel: string;
      postingDateLabel: string;
      declaredGrossLabel: string;
      syncComputedGrossButton: string;
      billedQtyLabel: string;
      invoiceUnitPriceLabel: string;
      ppnCodeLabel: string;
      pphCodeLabel: string;
      noneOption: string;
      selectOptionPlaceholder: string;
      notesLabel: string;
      previewButton: string;
      previewBusy: string;
      saveDraftButton: string;
      updateDraftButton: string;
      saveBusy: string;
      previewTitle: string;
      comparisonTitle: string;
      colOrderedAcceptedOpen: string;
      colBilledPrice: string;
      colVarianceSplit: string;
      colTaxes: string;
      journalPreviewTitle: string;
      colJournalSide: string;
      colJournalAccount: string;
      colJournalAmount: string;
      sideDebit: string;
      sideCredit: string;
      coveredStockLabel: string;
      uncoveredPpvLabel: string;
      projectedCostLabel: string;
      bdDiffLabel: string;
      netApLabel: string;
      stalePreviewNotice: string;
    };
    detail: {
      sectionTitle: string;
      closeButton: string;
      headerRef: string;
      headerVendor: string;
      headerDates: string;
      headerMatchStatus: string;
      headerPaymentBlock: string;
      headerTotals: string;
      colAction: string;
      openDetailButton: string;
      activeDetailButton: string;
      colLineVarianceOutcome: string;
      editDraftButton: string;
      blockingReasonsTitle: string;
      linesTitle: string;
      adjustmentsTitle: string;
      taxesTitle: string;
      evaluationsTitle: string;
      submitButton: string;
      submitBusy: string;
      approveButton: string;
      rejectButton: string;
      decideBusy: string;
      approveVarianceCheckbox: string;
      applyBlockCheckbox: string;
      decisionReasonLabel: string;
      decisionReasonPlaceholder: string;
      blockReasonLabel: string;
      sodSelfApprovalNotice: string;
      postSectionTitle: string;
      postingDateLabel: string;
      postButton: string;
      postConfirmButton: string;
      postCancelButton: string;
      postWarning: string;
      postBusy: string;
      blockControlTitle: string;
      holdPaymentButton: string;
      releasePaymentButton: string;
      blockBusy: string;
      blockActionReasonLabel: string;
      noPermSubmitHint: string;
      noPermApproveHint: string;
      noPermPostHint: string;
      defaultApproveReason: string;
      defaultRejectReason: string;
      defaultManualHoldReason: string;
      defaultBlockHoldReason: string;
      defaultReleaseReason: string;
    };
    micro: {
      unbilledGrniShort: string;
      poolOnHandShort: string;
      onHandBeforeBillShort: string;
      coveredShort: string;
      uncoveredShort: string;
      inv1300Short: string;
      ppv5200Short: string;
      openShort: string;
      dueShort: string;
      invShort: string;
      whtShort: string;
      varShort: string;
      netShort: string;
      macShort: string;
      ppToleranceShort: string;
      dqToleranceShort: string;
      bdLimitShort: string;
      priceShort: string;
      qtyShort: string;
      balanceShort: string;
      effectiveShort: string;
    };
    evaluationStageLabels: Record<string, string>;
    billStatusLabels: Record<string, string>;
    matchStatusLabels: Record<string, string>;
    dimensionOutcomeLabels: Record<string, string>;
    paymentBlockLabels: Record<string, string>;
    payableStatusLabels: Record<string, string>;
    taxRoleLabels: Record<string, string>;
    taxFamilyLabels: Record<string, string>;
    errors: Record<string, string>;
    matchReasonDetails: Record<string, string>;
  };
  returns: {
    pageTitle: string;
    lead: string;
    backToOverview: string;
    loadErrorTitle: string;
    retryButton: string;
    refreshButton: string;
    readOnlyBanner: string;
    od05PolicyBanner: string;
    od07PolicyBanner: string;
    matrixToggleShow: string;
    matrixToggleHide: string;
    matrixTitle: string;
    colMatrixCase: string;
    colMatrixResolution: string;
    colMatrixPrecondition: string;
    colMatrixEffect: string;
    colMatrixDisposition: string;
    stats: {
      pendingApprovalCount: string;
      openReplacementCount: string;
      unbilledGrniReversedTotal: string;
      supplierCreditNotesTotal: string;
    };
    tabListLabel: string;
    tabs: {
      queued: string;
      returns: string;
      replacements: string;
      credits: string;
    };
    subQueues: {
      m1Unvalued: string;
      m2Unbilled: string;
      m3Billed: string;
    };
    prepareReturnButton: string;
    receiveReplacementButton: string;
    openDetailButton: string;
    activeDetailButton: string;
    creditedShort: string;
    replacementBadgeShort: string;
    kpiUnits: {
      rpaShort: string;
      unitShort: string;
    };
    micro: {
      qtyShort: string;
      invShort: string;
      creditShort: string;
      delivShort: string;
      accShort: string;
      apDeltaShort: string;
      billShort: string;
      payableShort: string;
      baseShort: string;
      grniShort: string;
      poolShort: string;
      grniOpenShort: string;
      dockCustodyLabel: string;
    };
    matrixRulesByCode: Record<
      string,
      {
        label: string;
        resolution: string;
        precondition: string;
        effect: string;
      }
    >;
    paidAmountShort: string;
    emptyUnvaluedTitle: string;
    emptyUnvaluedBody: string;
    emptyUnbilledTitle: string;
    emptyUnbilledBody: string;
    emptyBilledTitle: string;
    emptyBilledBody: string;
    emptyReturnsTitle: string;
    emptyReturnsBody: string;
    emptyReplacementsTitle: string;
    emptyReplacementsBody: string;
    emptyCreditsTitle: string;
    emptyCreditsBody: string;
    colSourceDoc: string;
    colItemAndPo: string;
    colQtyEligible: string;
    colUnitCostPrice: string;
    colMatrixState: string;
    colAction: string;
    colReturnNumber: string;
    colCaseAndMode: string;
    colAmounts: string;
    colStatus: string;
    colRpaNumber: string;
    colRpaEntitlement: string;
    colRpaCost: string;
    colCreditNumber: string;
    colNotaRetur: string;
    colCreditBreakdown: string;
    colPostedRefs: string;
    composer: {
      title: string;
      closeButton: string;
      sourceSummaryLabel: string;
      caseTypeLabel: string;
      resolutionModeLabel: string;
      returnDateLabel: string;
      reasonCodeLabel: string;
      carrierRefLabel: string;
      carrierRefPlaceholder: string;
      taxReturnNoteLabel: string;
      taxReturnNotePlaceholder: string;
      taxReturnNoteHint: string;
      notesLabel: string;
      notesPlaceholder: string;
      lineQtyLabel: string;
      stockLocationLabel: string;
      noLocationNeeded: string;
      lineNotesLabel: string;
      previewButton: string;
      previewBusy: string;
      saveDraftButton: string;
      saveDraftBusy: string;
      updateDraftButton: string;
      previewTitle: string;
      previewBlockedLabel: string;
      previewSupportedLabel: string;
      previewBlockedGlNotice: string;
      previewZeroGlNotice: string;
      previewPeriodOpen: string;
      previewPeriodClosed: string;
      previewInventoryCredit: string;
      previewGrniReversal: string;
      previewCreditSubtotal: string;
      previewPpnReversal: string;
      previewCreditTotal: string;
      previewPpvDifference: string;
      journalPreviewTitle: string;
      colDebit: string;
      colCredit: string;
    };
    replacementModal: {
      title: string;
      subtitle: string;
      remainingEntitlementLabel: string;
      commercialPriceNote: string;
      authorizedCostLabel: string;
      receivedQtyLabel: string;
      receivedDateLabel: string;
      deliveryNoteLabel: string;
      deliveryNotePlaceholder: string;
      stationLabel: string;
      stationPlaceholder: string;
      vehicleRefLabel: string;
      notesLabel: string;
      flagInspectionLabel: string;
      submitButton: string;
      submitBusy: string;
      cancelButton: string;
    };
    detail: {
      selectPromptTitle: string;
      selectPromptBody: string;
      closeSheet: string;
      headerReturnNumber: string;
      headerSourceChain: string;
      headerSupplier: string;
      headerCaseResolution: string;
      lineageTitle: string;
      linesTitle: string;
      colItem: string;
      colQty: string;
      colInvGrni: string;
      colCreditPpnPpv: string;
      colSourceBucket: string;
      taxDeterminationsTitle: string;
      taxBaseLabel: string;
      taxAmountLabel: string;
      creditNoteSummaryTitle: string;
      replacementLinksTitle: string;
      livePreviewTitle: string;
      submitButton: string;
      submitBusy: string;
      decisionTitle: string;
      decisionReasonLabel: string;
      approveButton: string;
      rejectButton: string;
      decisionBusy: string;
      sodHint: string;
      executeTitle: string;
      postingDateLabel: string;
      executeButton: string;
      executeBusy: string;
      noPermManageHint: string;
      noPermApproveHint: string;
      noPermExecuteHint: string;
      defaultApproveReason: string;
      defaultRejectReason: string;
    };
    caseTypeLabels: Record<string, string>;
    resolutionModeLabels: Record<string, string>;
    statusLabels: Record<string, string>;
    dispositionLabels: Record<string, string>;
    rpaStatusLabels: Record<string, string>;
    reasonCodeLabels: Record<string, string>;
    errors: Record<string, string>;
  };
  payments: {
    pageTitle: string;
    lead: string;
    backToOverview: string;
    openPayablesLink: string;
    loadErrorTitle: string;
    retryButton: string;
    refreshButton: string;
    readOnlyBanner: string;
    od06PolicyBanner: string;
    policyToggleShow: string;
    policyToggleHide: string;
    policyStagesTitle: string;
    statsAriaLabel: string;
    preparedByPrefix: string;
    releasedByPrefix: string;
    clearingOpenShort: string;
    settledShort: string;
    paidShort: string;
    openShort: string;
    glCashPrefix: string;
    glClearingPrefix: string;
    statusActiveLabel: string;
    statusInactiveLabel: string;
    stageCards: {
      stage1Title: string;
      stage1Body: string;
      stage2Title: string;
      stage2Body: string;
      stage3Title: string;
      stage3Body: string;
      stage4Title: string;
      stage4Body: string;
    };
    stats: {
      openPayablesTotal: string;
      pendingReleaseTotal: string;
      outboundClearingOpen: string;
      reconciledBankTotal: string;
    };
    proofReconciled: string;
    proofMismatch: string;
    tabListLabel: string;
    tabs: {
      payments: string;
      reconciliation: string;
      accounts: string;
    };
    composer: {
      toggleOpen: string;
      toggleClose: string;
      title: string;
      bankAccountLabel: string;
      payableLabel: string;
      allocatedAmountLabel: string;
      beneficiaryBankLabel: string;
      beneficiaryAccountLabel: string;
      beneficiaryHolderLabel: string;
      paymentMethodLabel: string;
      paymentDateLabel: string;
      notesLabel: string;
      previewTitle: string;
      previewSimulationWarning: string;
      submitCreate: string;
      creating: string;
      noOpenPayables: string;
      noActiveBankAccounts: string;
    };
    tables: {
      paymentsTitle: string;
      emptyPayments: string;
      colPaymentRef: string;
      colSupplierBank: string;
      colStageAmount: string;
      colClearingJournal: string;
      colActions: string;
      openDetailCta: string;
      openPayablesTitle: string;
      emptyOpenPayables: string;
      colPayable: string;
      colInvoiceDue: string;
      colBalance: string;
      statementsTitle: string;
      emptyStatements: string;
      colStatement: string;
      colBankTotals: string;
      statementLinesTitle: string;
      emptyStatementLines: string;
      colLineRef: string;
      colDirectionAmt: string;
      colMatchStatus: string;
      colReconcileAction: string;
      matchesTitle: string;
      emptyMatches: string;
      colMatchNo: string;
      colMatchedDocs: string;
      colMatchGl: string;
      colReverseAction: string;
      bankAccountsTitle: string;
      emptyBankAccounts: string;
    };
    statementImport: {
      toggleOpen: string;
      toggleClose: string;
      title: string;
      bankAccountLabel: string;
      statementRefLabel: string;
      statementDateLabel: string;
      openingBalLabel: string;
      closingBalLabel: string;
      csvLabel: string;
      csvHelper: string;
      importCta: string;
      importing: string;
    };
    reconcilePanel: {
      matchAction: string;
      targetPaymentLabel: string;
      postingDateLabel: string;
      matchAmountLabel: string;
      confirmMatch: string;
      matching: string;
      cancelMatch: string;
      noEligiblePayments: string;
      reverseCta: string;
      reversing: string;
      reverseReasonLabel: string;
      defaultReverseReason: string;
    };
    bankConfig: {
      title: string;
      accountCodeLabel: string;
      bankNameLabel: string;
      branchNameLabel: string;
      accountNumberLabel: string;
      holderNameLabel: string;
      glCashLabel: string;
      glClearingLabel: string;
      saveCta: string;
      saving: string;
      clearingProofTitle: string;
      glClearingBalance: string;
      subledgerClearingBalance: string;
      discrepancyLabel: string;
      glCashBalance: string;
    };
    detail: {
      sheetLabel: string;
      closeLabel: string;
      headerPayment: string;
      headerBankBeneficiary: string;
      headerAmounts: string;
      stageBannerSimulated: string;
      stageBannerReleased: string;
      stageBannerReconciled: string;
      stageBannerRejected: string;
      allocationsTitle: string;
      colPayableNo: string;
      colInvoiceNo: string;
      colBefore: string;
      colAllocated: string;
      colAfter: string;
      instructionsTitle: string;
      noInstructions: string;
      simulateFileBtn: string;
      simulatingFile: string;
      simulationWarningBadge: string;
      submitBtn: string;
      submitting: string;
      releaseTitle: string;
      releaseRefLabel: string;
      postingDateLabel: string;
      releaseBtn: string;
      releasing: string;
      sodHint: string;
      noReleasePermHint: string;
      rejectTitle: string;
      rejectReasonLabel: string;
      rejectBtn: string;
      rejecting: string;
      defaultRejectReason: string;
      matchesSectionTitle: string;
      journalLabel: string;
      reversalJournalLabel: string;
    };
    statusLabels: Record<string, string>;
    statementLineStatusLabels: Record<string, string>;
    matchStatusLabels: Record<string, string>;
    methodLabels: Record<string, string>;
    errors: Record<string, string>;
  };
  salesOrders: {
    pageTitle: string;
    lead: string;
    backToOverview: string;
    refreshButton: string;
    readOnlyBanner: string;
    od09PolicyBanner: string;
    policyToggleShow: string;
    policyToggleHide: string;
    statsAriaLabel: string;
    policyCards: {
      rule1Title: string;
      rule1Body: string;
      rule2Title: string;
      rule2Body: string;
      rule3Title: string;
      rule3Body: string;
      rule4Title: string;
      rule4Body: string;
    };
    stats: {
      approvedTotalValue: string;
      pendingApprovalCount: string;
      approvedCount: string;
      totalOrderedBaseQty: string;
    };
    tabListLabel: string;
    tabs: {
      orders: string;
      editor: string;
      queue: string;
    };
    composer: {
      newDraftCta: string;
      titleCreate: string;
      titleEditDraft: string;
      titleEditAmendment: string;
      customerLabel: string;
      orderDateLabel: string;
      requestedDateLabel: string;
      termsDaysLabel: string;
      customerRefLabel: string;
      customerRefPlaceholder: string;
      deliveryAddressLabel: string;
      deliveryAddressPlaceholder: string;
      changeReasonLabel: string;
      changeReasonPlaceholder: string;
      notesLabel: string;
      notesPlaceholder: string;
      od09BannerNote: string;
      linesTitle: string;
      addLineBtn: string;
      removeLineBtn: string;
      colItem: string;
      colUom: string;
      colQty: string;
      colPrice: string;
      colTax: string;
      colTotal: string;
      colStockAvail: string;
      stockAvailBadge: string;
      stockOnHandPrefix: string;
      stockAvailablePrefix: string;
      noTaxOption: string;
      subtotalLabel: string;
      taxTotalLabel: string;
      grandTotalLabel: string;
      totalBaseQtyLabel: string;
      saveDraftCta: string;
      saving: string;
      resetEditorBtn: string;
      noEligibleMaster: string;
    };
    tables: {
      ordersTitle: string;
      emptyOrders: string;
      searchPlaceholder: string;
      statusFilterAll: string;
      colOrderDoc: string;
      colCustomerRef: string;
      colDatesTerms: string;
      colRevisionAmount: string;
      colStatus: string;
      colAction: string;
      detailCta: string;
      queueTitle: string;
      emptyQueue: string;
      submittedByPrefix: string;
      revPrefix: string;
      baseQtyShort: string;
      taxPrefix: string;
      openRevTag: string;
    };
    detail: {
      titlePrefix: string;
      closeLabel: string;
      headerCustomer: string;
      headerScheduleTerms: string;
      headerAmounts: string;
      refPrefix: string;
      termsSuffix: string;
      requestedPrefix: string;
      subtotalPrefix: string;
      taxPrefix: string;
      hashLabel: string;
      linesTitle: string;
      colLineItem: string;
      colLineQtyBase: string;
      colLinePriceTax: string;
      colLineTotal: string;
      diffTitle: string;
      diffHeaderTitle: string;
      diffNoHeaderChanges: string;
      diffGrandTotalDelta: string;
      diffBaseQtyDelta: string;
      approvalBannerDraft: string;
      approvalBannerPending: string;
      sodHint: string;
      noApprovePermHint: string;
      decisionReasonLabel: string;
      decisionReasonPlaceholder: string;
      approveCta: string;
      rejectCta: string;
      deciding: string;
      submitCta: string;
      submitting: string;
      editDraftCta: string;
      amendTitle: string;
      amendReasonLabel: string;
      amendReasonPlaceholder: string;
      amendCta: string;
      amending: string;
      closeOrCancelTitle: string;
      closeOrCancelReasonLabel: string;
      closeOrCancelReasonPlaceholder: string;
      closeCta: string;
      cancelCta: string;
      processingAction: string;
      revisionHistoryTitle: string;
      selectRevLabel: string;
      approvedByPrefix: string;
      diffFieldNames: Record<string, string>;
      diffChangeLabels: Record<string, string>;
    };
    statusLabels: Record<string, string>;
    revisionStatusLabels: Record<string, string>;
    fulfillmentLabels: Record<string, string>;
    errors: Record<string, string>;
  };
  fulfillment: {
    heading: string;
    lead: string;
    backToEntityLink: string;
    refreshButton: string;
    refreshing: string;
    loading: string;
    accessDeniedHeading: string;
    accessDeniedBody: string;
    readOnlyBanner: string;
    od10PolicyBanner: string;
    policyToggleShow: string;
    policyToggleHide: string;
    policyCards: {
      rule1Title: string;
      rule1Body: string;
      rule2Title: string;
      rule2Body: string;
      rule3Title: string;
      rule3Body: string;
      rule4Title: string;
      rule4Body: string;
    };
    statsAriaLabel: string;
    stats: {
      openOrderRemainingBaseQty: string;
      activeReservedBaseQty: string;
      pickedReadyToDispatchBaseQty: string;
      totalDispatchedCogsAmount: string;
    };
    tabListLabel: string;
    tabs: {
      orders: string;
      reservationsAndPicks: string;
      shipments: string;
    };
    ordersPanel: {
      title: string;
      empty: string;
      colSoCustomer: string;
      colLineItem: string;
      colProgressQty: string;
      colAvailBins: string;
      colAction: string;
      orderedPrefix: string;
      reservedPrefix: string;
      dispatchedPrefix: string;
      remainingReservePrefix: string;
      avgCostPrefix: string;
      availPrefix: string;
      lotPrefix: string;
      lotPolicyLabels: Record<string, string>;
      noEligibleBins: string;
      reserveBtn: string;
      drawerTitlePrefix: string;
      selectLocationLotLabel: string;
      reserveQtyLabel: string;
      notesLabel: string;
      notesPlaceholder: string;
      submitReserveCta: string;
      reserving: string;
      cancelDrawerBtn: string;
    };
    picksPanel: {
      reservationsTitle: string;
      emptyReservations: string;
      colRsvDoc: string;
      colSoLineItem: string;
      colLocLot: string;
      colReservedBalances: string;
      colAction: string;
      remainingPrefix: string;
      inPickPrefix: string;
      unallocPrefix: string;
      releaseBtn: string;
      releasing: string;
      createPickQuickBtn: string;
      creatingPick: string;
      picksTitle: string;
      emptyPicks: string;
      colPickDoc: string;
      colSoWarehouse: string;
      colPickLines: string;
      colPickQty: string;
      reqPrefix: string;
      pickedPrefix: string;
      dispatchedPrefix: string;
      remPrefix: string;
      maxPrefix: string;
      confirmPickBtn: string;
      confirmingPick: string;
      openDispatchDrawerBtn: string;
      dispatchDrawerTitlePrefix: string;
      dispatchDateLabel: string;
      deliveryNoteLabel: string;
      deliveryNotePlaceholder: string;
      carrierNameLabel: string;
      carrierNamePlaceholder: string;
      vehicleLabel: string;
      vehiclePlaceholder: string;
      dispatchQtyLabel: string;
      projectedCogsPrefix: string;
      submitDispatchCta: string;
      dispatching: string;
    };
    shipmentsPanel: {
      title: string;
      empty: string;
      colShipmentDoc: string;
      colCustomerDelivery: string;
      colItemsQty: string;
      colCogsLedger: string;
      colStatusEvidence: string;
      colAction: string;
      sjPrefix: string;
      movementPrefix: string;
      journalPrefix: string;
      podPrefix: string;
      openDeliverDrawerBtn: string;
      deliverDrawerTitlePrefix: string;
      confirmedByLabel: string;
      confirmedByPlaceholder: string;
      evidenceRefLabel: string;
      evidenceRefPlaceholder: string;
      submitDeliverCta: string;
      confirmingDelivery: string;
    };
    statusLabels: Record<string, string>;
    errors: Record<string, string>;
  };
  billing: {
    heading: string;
    lead: string;
    backToEntityLink: string;
    refreshButton: string;
    refreshing: string;
    loading: string;
    accessDeniedHeading: string;
    accessDeniedBody: string;
    readOnlyBanner: string;
    od07PolicyBanner: string;
    policyToggleShow: string;
    policyToggleHide: string;
    policyCards: {
      rule1Title: string;
      rule1Body: string;
      rule2Title: string;
      rule2Body: string;
      rule3Title: string;
      rule3Body: string;
      rule4Title: string;
      rule4Body: string;
    };
    statsAriaLabel: string;
    stats: {
      unbilledDispatchedQty: string;
      openDraftInvoicesCount: string;
      postedRevenueNetTotal: string;
      openReceivablesTotal: string;
    };
    tabListLabel: string;
    tabs: {
      billable: string;
      invoices: string;
      receivables: string;
    };
    billablePanel: {
      title: string;
      empty: string;
      colShipmentSo: string;
      colCustomerItem: string;
      colCapacity: string;
      colUnitPrice: string;
      colAction: string;
      shippedPrefix: string;
      billedPrefix: string;
      eligiblePrefix: string;
      draftInvoiceBtn: string;
      drawerTitlePrefix: string;
      cancelBtn: string;
      invoiceDateLabel: string;
      dueDateLabel: string;
      taxCodeLabel: string;
      evidenceRefLabel: string;
      evidenceRefPlaceholder: string;
      billQtyLabel: string;
      maxPrefix: string;
      notesLabel: string;
      notesPlaceholder: string;
      previewSubtotal: string;
      previewTax: string;
      previewGrandTotal: string;
      submitDraftCta: string;
      creatingDraft: string;
    };
    invoicesPanel: {
      title: string;
      empty: string;
      colDocType: string;
      colCustomerSo: string;
      colTaxEvidence: string;
      colAmounts: string;
      colStatusLedger: string;
      colAction: string;
      subtotalPrefix: string;
      taxPrefix: string;
      evidencePrefix: string;
      journalPrefix: string;
      creditOfPrefix: string;
      submitBtn: string;
      submitting: string;
      cancelBtn: string;
      cancelling: string;
      postBtn: string;
      creditBtn: string;
      postDrawerTitlePrefix: string;
      postWarningBanner: string;
      postEvidenceLabel: string;
      postEvidencePlaceholder: string;
      postPreviewHeader: string;
      glPreviewDrAr: string;
      glPreviewCrRevenue: string;
      glPreviewCrOutputVat: string;
      confirmPostCta: string;
      posting: string;
      creditDrawerTitlePrefix: string;
      creditDateLabel: string;
      creditEvidenceLabel: string;
      creditEvidencePlaceholder: string;
      creditQtyLabel: string;
      creditMaxPrefix: string;
      creditNotesLabel: string;
      creditNotesPlaceholder: string;
      confirmCreditCta: string;
      postingCredit: string;
    };
    receivablesPanel: {
      title: string;
      empty: string;
      colArDoc: string;
      colCustomer: string;
      colDates: string;
      colOriginalCredited: string;
      colOpenBalance: string;
      colStatusGl: string;
      originalPrefix: string;
      creditedPrefix: string;
      receivedPrefix: string;
      duePrefix: string;
    };
    docTypeLabels: Record<string, string>;
    statusLabels: Record<string, string>;
    arStatusLabels: Record<string, string>;
    errors: Record<string, string>;
  };
  receivables: {
    heading: string;
    lead: string;
    backToEntityLink: string;
    refreshButton: string;
    refreshing: string;
    loading: string;
    accessDeniedHeading: string;
    accessDeniedBody: string;
    readOnlyBanner: string;
    od09PolicyBanner: string;
    policyToggleShow: string;
    policyToggleHide: string;
    policyCards: {
      rule1Title: string;
      rule1Body: string;
      rule2Title: string;
      rule2Body: string;
      rule3Title: string;
      rule3Body: string;
      rule4Title: string;
      rule4Body: string;
    };
    statsAriaLabel: string;
    stats: {
      totalOpenReceivables: string;
      totalUnappliedReceipts: string;
      netArSubledger: string;
      glArControlBalance: string;
      glReconciledBadge: string;
      glVarianceBadge: string;
    };
    tabListLabel: string;
    tabs: {
      bankAndReceipts: string;
      allocations: string;
      aging: string;
    };
    bankPanel: {
      title: string;
      empty: string;
      importCsvBtn: string;
      colDateRef: string;
      colBankCounterparty: string;
      colAmount: string;
      colStatus: string;
      colAction: string;
      confirmReceiptBtn: string;
      importDrawerTitle: string;
      bankAccountLabel: string;
      stmtRefLabel: string;
      stmtDateLabel: string;
      csvLabel: string;
      submitImportCta: string;
      importing: string;
      cancelBtn: string;
      confirmDrawerTitlePrefix: string;
      customerLabel: string;
      receiptDateLabel: string;
      notesLabel: string;
      notesPlaceholder: string;
      initialAllocHeader: string;
      receivedPrefix: string;
      allocatedPrefix: string;
      unappliedPrefix: string;
      openInvoicePrefix: string;
      noOpenInvoicesForCustomer: string;
      confirmReceiptCta: string;
      confirming: string;
    };
    receiptsPanel: {
      title: string;
      empty: string;
      colReceiptDoc: string;
      colCustomerBank: string;
      colAmounts: string;
      colAllocations: string;
      colStatusGl: string;
      colAction: string;
      receivedPrefix: string;
      allocatedPrefix: string;
      unappliedPrefix: string;
      bankRefPrefix: string;
      journalPrefix: string;
      reversalJournalPrefix: string;
      allocateBtn: string;
      reverseBtn: string;
      allocateDrawerTitlePrefix: string;
      noOpenInvoicesToAllocate: string;
      confirmAllocateCta: string;
      allocating: string;
      reverseDrawerTitlePrefix: string;
      reverseDateLabel: string;
      reverseReasonLabel: string;
      reverseReasonPlaceholder: string;
      confirmReverseCta: string;
      reversing: string;
    };
    agingPanel: {
      title: string;
      empty: string;
      asOfLabel: string;
      colCustomer: string;
      colCurrent: string;
      col1To30: string;
      col31To60: string;
      col61To90: string;
      colOver90: string;
      colUnapplied: string;
      colNetAr: string;
      totalRowLabel: string;
    };
    bankStatusLabels: Record<string, string>;
    receiptStatusLabels: Record<string, string>;
    errors: Record<string, string>;
  };
  reports: {
    heading: string;
    range: Record<string, string>;
    close: Record<string, string>;
    lead: string;
    backToEntity: string;
    readOnlyNotice: string;
    governanceTitle: string;
    governanceBody: string;
    periodLabel: string;
    refreshButton: string;
    exportCsvButton: string;
    kpiTbBalanceLabel: string;
    kpiTbBalancedBadge: string;
    kpiTbUnbalancedBadge: string;
    kpiNetIncomeLabel: string;
    kpiTotalAssetsLabel: string;
    kpiControlStatusLabel: string;
    kpiAllReconciled: string;
    kpiVariancesFound: string;
    tabReconciliationClose: string;
    tabTrialBalance: string;
    tabStatements: string;
    tabAgingSummary: string;
    reconciliationsTitle: string;
    reconciliationsSubtitle: string;
    colControlAccount: string;
    colGlBalance: string;
    colSubledgerBalance: string;
    colVariance: string;
    colOpenItems: string;
    colStatus: string;
    colDrilldown: string;
    drilldownButton: string;
    periodCloseTitle: string;
    periodCloseSubtitle: string;
    colPeriodCode: string;
    colDateRange: string;
    colPeriodStatus: string;
    colCloseNote: string;
    colActions: string;
    closePeriodButton: string;
    lockPeriodButton: string;
    reopenPeriodButton: string;
    closeHistoryTitle: string;
    closeHistoryEmpty: string;
    colReviewTime: string;
    colReviewAction: string;
    colReviewTb: string;
    colReviewVariances: string;
    colReviewReason: string;
    tbTitle: string;
    tbSubtitle: string;
    colAccount: string;
    colType: string;
    colOpeningDr: string;
    colOpeningCr: string;
    colPeriodDr: string;
    colPeriodCr: string;
    colEndingDr: string;
    colEndingCr: string;
    tbTotalLabel: string;
    tbEmpty: string;
    pnlTitle: string;
    pnlRevenueHeading: string;
    pnlExpenseHeading: string;
    pnlTotalRevenue: string;
    pnlTotalExpense: string;
    pnlNetIncome: string;
    bsTitle: string;
    bsAssetHeading: string;
    bsLiabilityHeading: string;
    bsEquityHeading: string;
    bsCurrentEarnings: string;
    bsTotalAssets: string;
    bsTotalLiabEquity: string;
    bsBalancedBadge: string;
    bsUnbalancedBadge: string;
    agingTitle: string;
    agingSubtitle: string;
    agingApHeading: string;
    agingArHeading: string;
    agingCurrent: string;
    aging1To30: string;
    aging31To60: string;
    aging61To90: string;
    agingOver90: string;
    agingTotalOpen: string;
    agingOpenCountSuffix: string;
    drilldownTitle: string;
    drilldownLoading: string;
    drilldownEmpty: string;
    drilldownCloseButton: string;
    colJournalNumber: string;
    colPostingDate: string;
    colSource: string;
    colDescription: string;
    colDebit: string;
    colCredit: string;
    colRunningBalance: string;
    drawerCloseTitle: string;
    drawerLockTitle: string;
    drawerReopenTitle: string;
    drawerNoteLabel: string;
    drawerNotePlaceholder: string;
    drawerReasonLabel: string;
    drawerReasonPlaceholder: string;
    drawerSubmitClose: string;
    drawerSubmitLock: string;
    drawerSubmitReopen: string;
    drawerCancel: string;
    drawerBusy: string;
    successClosed: string;
    successLocked: string;
    successReopened: string;
    statusLabels: Record<string, string>;
    reconciliationStatusLabels: Record<string, string>;
    actionTypeLabels: Record<string, string>;
    accountTypeLabels: Record<string, string>;
    kpiAriaLabel: string;
    sourceModuleLabels: Record<string, string>;
    sourceDocumentTypeLabels: Record<string, string>;
    errors: Record<string, string>;
  };
  documents: {
    heading: string;
    lead: string;
    backToEntity: string;
    readOnlyNotice: string;
    governanceTitle: string;
    governanceBody: string;
    kpiAriaLabel: string;
    kpiTotalDocs: string;
    kpiExceptions: string;
    kpiAuditEvents: string;
    kpiOutboxStatus: string;
    kpiNoExceptions: string;
    kpiExceptionsActive: string;
    kpiOutboxHealthy: string;
    kpiOutboxFailedSuffix: string;
    uploadOpenButton: string;
    exportAuditCsvButton: string;
    refreshButton: string;
    searchPlaceholder: string;
    filterCategoryAll: string;
    tabDocuments: string;
    tabExceptionsOutbox: string;
    tabAudit: string;
    drawerTitle: string;
    drawerFileLabel: string;
    drawerCategoryLabel: string;
    drawerSourceModuleLabel: string;
    drawerSourceTypeLabel: string;
    drawerSourceNumberLabel: string;
    drawerSourceNumberPlaceholder: string;
    drawerSourceIdLabel: string;
    drawerSourceIdPlaceholder: string;
    drawerNotesLabel: string;
    drawerNotesPlaceholder: string;
    drawerSubmit: string;
    drawerBusy: string;
    drawerCancel: string;
    docsTitle: string;
    docsEmpty: string;
    colDocNumber: string;
    colFile: string;
    colCategory: string;
    colSourceRef: string;
    colIntegrity: string;
    colUploadedAt: string;
    colActions: string;
    downloadButton: string;
    pdfSummaryButton: string;
    exceptionsTitle: string;
    exceptionsEmpty: string;
    outboxTitle: string;
    outboxEmpty: string;
    colTopic: string;
    colStatus: string;
    colAttempts: string;
    colLastError: string;
    colCreatedAt: string;
    retryButton: string;
    auditTitle: string;
    auditEmpty: string;
    colEventType: string;
    colSubject: string;
    colSummary: string;
    colTime: string;
    successUploaded: string;
    successRetried: string;
    categoryLabels: Record<string, string>;
    severityLabels: Record<string, string>;
    outboxStatusLabels: Record<string, string>;
    errors: Record<string, string>;
  };
}

export const MESSAGES: Record<SupportedLocale, Dictionary> = {
  "id-ID": {
    appName: "Orphac Athera",
    envLabel: "Ruang kerja bisnis",
    localeLabel: "Bahasa",
    profile: {
      title: "Profil akun",
      identity: "Detail akun",
      language: "Bahasa tampilan",
      languageScope: "Pengaturan ini berlaku untuk Athera di browser ini.",
      switchLanguage: "Ganti bahasa ke {language}?",
      applyLanguage: "Ganti bahasa",
      theme: "Tampilan",
      themeScope: "Pengaturan ini berlaku untuk Athera di browser ini.",
      switchTheme: "Ganti tampilan ke {theme}?",
      applyTheme: "Ganti tampilan",
      themeLight: "Terang",
      themeDark: "Gelap",
      cancel: "Batal",
      signOutTitle: "Keluar dari Athera?",
      signOutBody: "Anda perlu masuk lagi untuk membuka ruang kerja.",
    },
    notFound: {
      title: "Halaman tidak ditemukan",
      body: "Halaman yang Anda cari tidak tersedia. Periksa alamat atau kembali ke halaman utama.",
      home: "Kembali ke halaman utama",
    },
    login: {
      heading: "Masuk ke sistem operasional",
      subtitle: "Masuk dengan akun organisasi Anda.",
      emailLabel: "Email perusahaan",
      emailPlaceholder: "nama@perusahaan.co.id",
      passwordLabel: "Kata sandi",
      rememberLabel: "Tetap masuk setelah peramban ditutup (maks. 12 jam; keluar setelah 30 menit tanpa aktivitas)",
      submitIdle: "Masuk ke Athera",
      submitBusy: "Memverifikasi kredensial...",
      showPassword: "Tampilkan kata sandi",
      hidePassword: "Sembunyikan kata sandi",
      mfaChallengeBody: "Masukkan kode 6 digit dari aplikasi Authenticator untuk menyelesaikan proses masuk.",
      mfaCodeLabel: "Kode sekali pakai",
      mfaCodePlaceholder: "123456",
      mfaMethodTotp: "Kode authenticator",
      mfaMethodRecovery: "Kode pemulihan",
      mfaRecoveryLabel: "Kode pemulihan",
      mfaRecoveryPlaceholder: "XXXXX-XXXXX",
      mfaSubmitIdle: "Verifikasi dan masuk",
      mfaSubmitBusy: "Memverifikasi kode...",
      mfaBackToPassword: "Kembali ke kata sandi",
      securityNoteTitle: "Akses akun",
      securityPoints: [
        "Gunakan akun organisasi Anda untuk masuk.",
        "Keluar setelah Anda selesai menggunakan perangkat bersama.",
        "Anda hanya dapat membuka ruang kerja yang telah diberikan administrator kepada Anda.",
      ],
      demoHintTitle: "Akun demo",
      demoHintBody: "Gunakan email dan kata sandi demo Anda untuk menjelajahi ruang kerja contoh.",
      errors: {
        invalid_credentials: "Email atau kata sandi salah, atau proses masuk dijeda sementara setelah beberapa kali gagal. Tunggu beberapa menit lalu coba lagi.",
        login_rate_limited: "Terlalu banyak percobaan masuk. Tunggu sebentar lalu coba lagi.",
        account_locked: "Akun dikunci sementara setelah beberapa kali gagal masuk. Tunggu beberapa menit.",
        account_inactive: "Akun Anda dinonaktifkan. Hubungi Administrator Organisasi.",
        csrf_validation_failed: "Sesi formulir kedaluwarsa. Coba masuk lagi.",
        validation_error: "Isi alamat email dan kata sandi terlebih dahulu.",
        mfa_challenge_required: "Verifikasi MFA diperlukan. Masukkan kode 6 digit dari aplikasi Authenticator.",
        mfa_challenge_invalid: "Kode verifikasi tidak valid atau sudah kedaluwarsa. Masuk kembali.",
        mfa_code_required: "Masukkan kode 6 digit dari aplikasi Authenticator.",
        session_conflict: "Sesi aktif sudah ada. Keluar terlebih dahulu sebelum masuk lagi.",
        step_up_required: "Aksi ini memerlukan verifikasi ulang identitas terbaru.",
        upstream_unavailable: "Athera tidak tersedia. Coba lagi sebentar lagi.",
        unknown: "Gagal memproses permintaan masuk. Coba beberapa saat lagi.",
      },
    },
    shell: {
      skipToMain: "Lewati ke konten utama",
      scopeUnboundBadge: "Tanpa ruang kerja aktif",
      scopeCompactBadge: "Belum ada ruang kerja aktif",
      scopeUnboundHint: "Hubungi Administrator Organisasi untuk keanggotaan tenant dan izin perusahaan.",
      scopeBoundHint: "Konteks tenant dan perusahaan diterapkan pada setiap permintaan sesuai hak akses Anda.",
      selectScope: "Pilih perusahaan",
      switchScopeLabel: "Ganti ruang kerja perusahaan",
      scopeMenuHeading: "Perusahaan",
      openDirectoryLink: "Buka direktori ruang kerja",
      activeTag: "Aktif",
      signOut: "Keluar",
      signingOut: "Mengakhiri sesi...",
      logoutError: "Gagal mengakhiri sesi dengan aman. Coba lagi.",
      navTitle: "Modul operasional",
      openMenu: "Buka menu navigasi",
      closeMenu: "Tutup menu navigasi",
      navItems: {
        overview: "Ringkasan",
        workspaces: "Perusahaan",
        invitations: "Undangan",
        partners: "Mitra bisnis",
        catalog: "Barang & satuan",
        approvals: "Persetujuan",
        procurement: "Pesanan pembelian",
        receiving: "Penerimaan barang",
        returns: "Retur pemasok",
        inventory: "Persediaan",
        payables: "Tagihan pemasok",
        payments: "Pembayaran & bank",
        sales: "Penjualan",
        fulfillment: "Pengambilan & pengiriman",
        billing: "Faktur pelanggan",
        receivables: "Pembayaran pelanggan",
        finance: "Buku besar",
        reports: "Laporan & tutup buku",
        documents: "Dokumen",
        admin: "Administrasi",
      },
      lockedSuffix: "Tidak diotorisasi pada perusahaan ini",
      permittedSuffix: "Izin aktif; modul belum tersedia",
      navGroups: {
        purchasing: "Pembelian",
        sales: "Penjualan",
        finance: "Keuangan",
      },
      collapseNav: "Ciutkan sidebar",
      expandNav: "Buka sidebar",
      breadcrumbLabel: "Breadcrumb",
      modulePlannedHint: "Segera",
      sessionHeading: "Ringkasan identitas & otorisasi sesi",
      sessionLead: "Status akun dan ruang kerja aktif Anda.",
      recordCardTitle: "Rekam identitas akun",
      fieldUser: "Nama tampilan",
      fieldEmail: "Email terdaftar",
      fieldLocale: "Preferensi bahasa",
      fieldLastLogin: "Masuk terakhir (WIB)",
      fieldWorkspaceStatus: "Status ruang kerja",
      workspaceAccessActive: "Aktif",
      fieldAuthorizedCount: "Perusahaan diotorisasi",
      fieldMfaStatus: "Autentikator MFA (TOTP)",
      boundaryTitle: "Batas akses anda",
      boundaryBody:
        "Setiap permintaan ruang kerja diverifikasi terhadap keanggotaan dan izin entitas Anda; data di luar hak akses Anda tidak dapat dibaca maupun diubah.",
      nextStepHeading: "Ruang kerja perusahaan hukum",
      nextStepBodyActive:
        "Buka direktori ruang kerja untuk masuk ke entitas hukum yang Anda miliki atau berpindah konteks secara aman.",
      nextStepBodyEmpty:
        "Akun ini belum memiliki keanggotaan tenant atau izin entitas aktif. Gunakan token undangan atau hubungi admin organisasi.",
      openDirectoryCta: "Buka direktori ruang kerja",
      loadingSession: "Memeriksa sesi aktif...",
      errorHeading: "Gagal memverifikasi sesi",
      errorRetry: "Coba lagi",
      errorBackToLogin: "Kembali ke masuk",
      search: {
        trigger: "Cari halaman atau perusahaan…",
        label: "Cari atau lompat ke",
        tooltip: "Cari (\u2318K)",
        groupPages: "Halaman",
        groupEntities: "Perusahaan",
        empty: "Tidak ada hasil.",
        hints: "↑↓ pilih · ↵ buka · esc tutup",
      },
      entityMenuHeading: "Perusahaan",
      settings: "Pengaturan",
    },
    stepUp: {
      title: "Verifikasi ulang diperlukan",
      description: "Aksi yang Anda coba memerlukan bukti identitas terbaru pada sesi ini.",
      passwordTab: "Kata sandi",
      totpTab: "Kode TOTP",
      passkeyTab: "Passkey",
      passkeyHint: "Gunakan passkey terdaftar pada akun ini untuk memverifikasi.",
      passwordLabel: "Kata sandi akun",
      codeLabel: "Kode 6 digit authenticator",
      codePlaceholder: "123456",
      submitIdle: "Verifikasi",
      submitBusy: "Memverifikasi...",
      cancel: "Batal",
      close: "Tutup",
      successBody: "Verifikasi berhasil untuk sesi ini dalam beberapa menit ke depan.",
      retryHint: "Ulangi aksi Anda yang tadi untuk melanjutkan.",
      errors: {
        step_up_failed: "Bukti tidak dapat diverifikasi. Periksa dan coba lagi.",
        invalid_step_up_request: "Pilih satu metode dan lengkapi bukti yang diminta.",
        unauthenticated: "Sesi berakhir. Masuk kembali untuk melanjutkan.",
        unknown: "Verifikasi gagal diproses. Coba beberapa saat lagi.",
      },
    },
    mfa: {
      cardTitle: "Keamanan MFA TOTP (persetujuan berisiko tinggi)",
      enabledBadge: "MFA aktif",
      disabledBadge: "MFA belum aktif",
      description: "Diwajibkan untuk menyetujui kebijakan persetujuan berisiko tinggi pada perusahaan.",
      setupButton: "Siapkan kunci TOTP",
      setupBusy: "Membuat kunci...",
      sharedKeyLabel: "Kunci rahasia authenticator (Base32)",
      codeLabel: "Kode 6 digit authenticator",
      codePlaceholder: "123456",
      verifyButton: "Verifikasi & aktifkan MFA",
      verifyBusy: "Memverifikasi...",
      verifiedNotice: "MFA TOTP aktif untuk akun ini.",
      codeRequiredError: "Masukkan kode 6 digit dari aplikasi Authenticator.",
    },
    invitations: {
      heading: "Terima undangan organisasi",
      lead: "Masukkan token undangan sekali pakai dari Administrator Organisasi menggunakan akun email yang cocok.",
      cardTitle: "Aktivasi undangan perusahaan hukum",
      tokenLabel: "Token undangan",
      tokenPlaceholder: "Tempel token undangan di sini",
      submitButton: "Terima undangan & aktifkan akses",
      submitBusy: "Memvalidasi undangan...",
      successTitle: "Undangan diterima",
      successBody: "Keanggotaan dan izin perusahaan baru telah diaktifkan tanpa mengaktifkan ulang izin lama yang pernah dicabut.",
      enterGrantedEntity: "Masuk ke perusahaan sekarang",
      tokenRequiredError: "Masukkan token undangan sekali pakai dari administrator.",
      errors: {
        invitation_not_found: "Token undangan tidak dikenali.",
        invitation_expired: "Undangan telah kedaluwarsa. Minta administrator membuat undangan baru.",
        invitation_revoked: "Undangan telah dicabut oleh administrator.",
        invitation_already_accepted: "Undangan ini sudah digunakan sebelumnya.",
        invitation_email_mismatch: "Email akun yang sedang masuk tidak cocok dengan penerima undangan.",
      },
    },
    workspaces: {
      heading: "Direktori ruang kerja",
      lead: "Hanya tenant dan perusahaan hukum dengan keanggotaan serta izin aktif yang ditampilkan untuk akun Anda.",
      tenantCountLabel: "Tenant aktif",
      entityCountLabel: "Perusahaan diotorisasi",
      colCode: "Kode perusahaan",
      colName: "Nama perusahaan hukum",
      colEntity: "Perusahaan hukum",
      colNpwp: "NPWP",
      colFiscal: "Mata uang & zona waktu",
      colFiscalProfile: "NPWP & konteks fiskal",
      colGrants: "Izin aktif",
      colAction: "Tindakan",
      enterWorkspace: "Masuk ruang kerja",
      activeStatus: "Aktif",
      noNpwp: "Belum diisi",
      emptyTitle: "Belum ada ruang kerja yang diotorisasi",
      emptyBody:
        "Akun Anda terverifikasi, namun belum memiliki keanggotaan tenant maupun izin entitas hukum yang aktif. Akses bersifat ditolak secara default.",
      emptyIdentityRef: "Referensi akun terautentikasi",
      emptyGuidanceTitle: "Cara memperoleh akses ruang kerja",
      emptyGuidanceStep1: "Minta Administrator Organisasi membuat undangan pada menu Administrasi perusahaan untuk email akun Anda.",
      emptyGuidanceStep2: "Setelah menerima token undangan, buka halaman Terima Undangan untuk mengaktifkan akses perusahaan.",
      openInvitationCta: "Masukkan token undangan",
      devConsoleCta: "Konsol pengembangan",
    },
    entitySheet: {
      backToDirectory: "Direktori ruang kerja",
      contextCardTitle: "Profil perusahaan hukum & konteks fiskal",
      fieldTenant: "Tenant induk",
      fieldEntityCode: "Kode perusahaan",
      fieldEntityName: "Nama perusahaan hukum",
      fieldNpwp: "NPWP perusahaan",
      fieldCurrency: "Mata uang fungsional",
      fieldCountryTz: "Yurisdiksi & zona waktu",
      fieldEvaluatedAt: "Waktu evaluasi (WIB)",
      permissionsCardTitle: "Izin efektif & kesiapan modul",
      colModule: "Modul operasional",
      colPermission: "Kode izin",
      colReadiness: "Status kesiapan",
      availableState: "Tersedia",
      permittedPlannedState: "Belum tersedia",
      notGrantedState: "Tidak memiliki akses",
      loadingEntity: "Memuat ruang kerja perusahaan terisolasi...",
      unavailableTitle: "Ruang kerja tidak tersedia",
      unavailableBody:
        "Tenant atau entitas hukum yang diminta tidak ditemukan atau berada di luar otorisasi aktif akun Anda.",
      forbiddenTitle: "Izin perusahaan tidak mencukupi",
      forbiddenBody:
        "Anda diotorisasi pada entitas ini, namun izin khusus yang diminta tidak tersedia pada penugasan Anda.",
      returnWorkspaces: "Kembali ke direktori ruang kerja",
      moduleNames: {
        overview: "Ringkasan perusahaan & tata kelola",
        partners: "Mitra pemasok & pelanggan",
        catalog: "Katalog barang & satuan satuan",
        approvals: "Kotak masuk & persetujuan penyetuju kedua",
        procurement: "Pesanan pembelian, penerimaan & pemasok",
        receiving: "Penerimaan di dermaga (tanpa valuasi)",
        returns: "Retur & kredit pemasok (SRN / RPA / SCN)",
        inventory: "Persediaan & buku besar stok",
        payables: "Hutang usaha, pencocokan faktur & selisih harga",
        payments: "Pembayaran pemasok, kliring keluar & rekonsiliasi bank",
        sales: "Penjualan & penagihan",
        fulfillment: "Pemenuhan SO, reservasi, pick & pengiriman",
        billing: "Penagihan pelanggan, pajak keluaran & piutang",
        receivables: "Penerimaan pelanggan, alokasi & umur piutang",
        finance: "Keuangan, pajak PPN/PPh & buku besar",
        reports: "Laporan keuangan, rekonsiliasi kontrol & tutup buku",
        documents: "Dokumen bukti, antrean pengecualian & jejak audit",
        admin: "Administrasi organisasi, undangan & audit",
      },
    },
    approvals: {
      heading: "Kotak masuk persetujuan penyetuju kedua",
      lead: "Ajukan permintaan izin perusahaan atau putuskan permintaan tertunda secara independen. Pengaju tidak boleh menyetujui permintaannya sendiri.",
      requestCardTitle: "Ajukan permintaan izin perusahaan",
      policyLabel: "Kebijakan persetujuan",
      policyLabels: {
        SENSITIVE_ACCESS_CHANGE: "Perubahan akses sensitif",
        HIGH_RISK_PRIVILEGE_ESCALATION: "Peningkatan hak istimewa berisiko tinggi (MFA)",
        PURCHASE_ORDER_COMMITMENT: "Komitmen pesanan pembelian",
        SUPPLIER_BILL_POSTING: "Posting faktur pemasok",
        SUPPLIER_RETURN_AUTHORIZATION: "Otorisasi retur pemasok",
      },
      permissionLabel: "Izin yang diminta",
      reasonLabel: "Justifikasi operasional",
      reasonPlaceholder: "Contoh: perlu akses stok Q4",
      submitButton: "Kirim permintaan persetujuan",
      submitBusy: "Mengirim permintaan...",
      casesCardTitle: "Daftar kasus persetujuan perusahaan",
      emptyCases: "Belum ada kasus persetujuan pada perusahaan ini.",
      colCase: "Permintaan & kebijakan",
      colRequester: "Pengaju & pemutus",
      colPolicy: "Aturan kebijakan",
      colStatus: "Status keputusan",
      colDecisionAction: "Keputusan independen",
      statusPending: "Menunggu keputusan",
      statusApproved: "Disetujui",
      statusRejected: "Ditolak",
      selfApprovalNotice: "Aturan persetujuan independen: Anda adalah pengaju atau penerima manfaat kasus ini; persetujuan hanya dapat dilakukan oleh pemutus lain.",
      mfaRequiredTag: "Wajib MFA",
      reasonRequiredError: "Tuliskan justifikasi operasional sebelum mengirim permintaan.",
      decisionReasonPlaceholder: "Alasan persetujuan / penolakan...",
      decisionReasonRequired: "Tuliskan alasan keputusan sebelum menyetujui atau menolak.",
      mfaEnrollPrompt: "Kebijakan ini mewajibkan MFA TOTP aktif sebelum Anda dapat memutuskan permintaan.",
      mfaEnrollLink: "Aktifkan MFA di halaman akun",
      decidedPrefix: "Diputuskan",
      approveButton: "Setujui",
      rejectButton: "Tolak",
      decidingBusy: "Memproses...",
      errors: {
        four_eyes_self_approval_forbidden: "Aturan penyetuju kedua melarang menyetujui permintaan Anda sendiri.",
        mfa_required: "Kebijakan ini mewajibkan akun pemutus mengaktifkan MFA TOTP terlebih dahulu.",
        case_already_decided: "Kasus persetujuan ini sudah diputuskan sebelumnya.",
      },
    },
    admin: {
      heading: "Administrasi perusahaan, undangan & audit",
      lead: "Kelola anggota tenant, undangan sekali pakai, izin per perusahaan, log audit, dan pengiriman outbox.",
      outboxCardTitle: "Status outbox transaksional tenant",
      outboxPending: "Tertunda",
      outboxProcessed: "Diproses",
      outboxFailed: "Gagal",
      dispatchOutboxButton: "Proses antrean outbox",
      dispatchBusy: "Memproses outbox...",
      membersCardTitle: "Anggota tenant & izin perusahaan",
      colMember: "Pengguna & MFA",
      colMembershipState: "Status keanggotaan",
      colGrants: "Izin perusahaan ini",
      colMemberActions: "Tindakan administrasi",
      addPermissionLabel: "Tambah izin",
      grantButton: "Berikan",
      suspendButton: "Tangguhkan",
      revokeButton: "Cabut akses",
      mfaActiveTag: "MFA aktif",
      mfaOffTag: "Tanpa MFA",
      selfLockedHint: "Akun sendiri",
      statusLabels: {
        ACTIVE: "Aktif",
        SUSPENDED: "Ditangguhkan",
        REVOKED: "Dicabut",
        PENDING: "Menunggu",
        ACCEPTED: "Diterima",
        EXPIRED: "Kedaluwarsa",
      },
      inviteCardTitle: "Undang pengguna ke perusahaan ini",
      inviteEmailLabel: "Email penerima",
      inviteEmailPlaceholder: "staf@demo.athera.local",
      inviteEmailRequiredError: "Masukkan alamat email penerima yang valid.",
      inviteRoleLabel: "Templat peran",
      inviteExpiryLabel: "Masa berlaku (jam)",
      createInviteButton: "Buat undangan",
      createInviteBusy: "Membuat undangan...",
      tokenCreatedTitle: "Token undangan sekali pakai dibuat",
      tokenCreatedNote: "Salin token atau tautan ini sekarang; server hanya menyimpan sidik jari token, bukan token itu sendiri:",
      copyTokenButton: "Salin token",
      copiedTokenLabel: "Tersalin",
      openRedeemLink: "Buka halaman penukaran token",
      revokeInviteButton: "Cabut undangan",
      colInviteEmail: "Email undangan",
      colInviteRole: "Peran",
      colInviteStatus: "Status",
      colInviteExpiry: "Kedaluwarsa (WIB)",
      colInviteAction: "Tindakan",
      auditCardTitle: "Jejak audit perusahaan",
      colAuditTime: "Waktu (WIB)",
      colAuditEvent: "Peristiwa",
      colAuditActor: "Aktor",
      colAuditSummary: "Ringkasan",
      emptyAudit: "Belum ada catatan audit tercatat.",
      errors: {
        invalid_permission_code: "Kode izin tidak terdaftar dalam katalog resmi.",
        grant_already_exists: "Izin tersebut sudah aktif dimiliki pengguna.",
      },
    },
    partners: {
      heading: "Mitra bisnis (pemasok & pelanggan)",
      lead: "Data induk mitra dipakai bersama per tenant, sedangkan kelayakan operasional dikunci per perusahaan hukum.",
      backToEntity: "Ringkasan perusahaan",
      readOnlyNotice: "Mode baca saja: Anda dapat melihat data mitra namun tidak memiliki hak mengubahnya.",
      od07MetadataNotice: "Catatan: NPWP dan status PKP dicatat sebagai metadata master saja; perhitungan tarif PPN/PPh ditangani terpisah pada modul pajak.",
      filterCardTitle: "Cari & saring mitra bisnis",
      searchLabel: "Cari kode / nama",
      searchPlaceholder: "Contoh: PT-DUAL-01 atau mitra niaga",
      roleFilterLabel: "Peran mitra",
      roleFilterAll: "Semua peran",
      roleFilterSupplier: "Pemasok",
      roleFilterCustomer: "Pelanggan",
      statusFilterLabel: "Status",
      statusFilterAll: "Semua status",
      eligibleOnlyLabel: "Hanya layak di perusahaan ini",
      createCardTitle: "Daftarkan mitra bisnis baru",
      codeLabel: "Kode mitra",
      codePlaceholder: "PT-DAGANG-01",
      legalNameLabel: "Nama badan hukum",
      legalNamePlaceholder: "PT dagang serba usaha nusantara",
      displayNameLabel: "Nama tampilan",
      displayNamePlaceholder: "Dagang serba usaha",
      rolesLabel: "Peran transaksi",
      roleSupplierCheck: "Pemasok (supplier)",
      roleCustomerCheck: "Pelanggan (customer)",
      npwpLabel: "NPWP (opsional)",
      npwpPlaceholder: "01.333.444.5-011.000",
      pkpLabel: "Metadata PKP",
      scopeModeLabel: "Cakupan perusahaan",
      createButton: "Simpan mitra baru",
      createBusy: "Menyimpan mitra...",
      listCardTitle: "Daftar mitra bisnis tenant",
      emptyList: "Tidak ada mitra yang sesuai dengan filter.",
      colCodeName: "Kode & nama mitra",
      colRoles: "Peran",
      colScopeTax: "Cakupan & metadata PKP",
      colEligibility: "Kelayakan perusahaan aktif",
      colStatusAction: "Status & rincian",
      inspectButton: "Kelola rincian",
      viewDetailsButton: "Lihat rincian",
      roleBothBadge: "Pemasok & pelanggan",
      roleSupplierBadge: "Pemasok",
      roleCustomerBadge: "Pelanggan",
      supplierEligibleTag: "Bisa beli",
      customerEligibleTag: "Bisa jual",
      ineligibleTag: "Tidak layak di perusahaan ini",
      detailCardTitle: "Rincian mitra, kontak & kelayakan perusahaan",
      deactivateButton: "Nonaktifkan mitra",
      activateButton: "Aktifkan kembali",
      scopeAllOption: "Semua perusahaan aktif",
      scopeRestrictedOption: "Perusahaan terpilih saja",
      updateScopeLabel: "Ubah mode cakupan",
      updateScopeButton: "Terapkan mode cakupan",
      contactsTitle: "Daftar kontak mitra",
      emptyContacts: "Belum ada kontak terdaftar untuk mitra ini.",
      contactNameLabel: "Nama kontak",
      contactNamePlaceholder: "Dian permata",
      contactRoleLabel: "Peran kontak",
      contactEmailLabel: "Email kontak",
      contactEmailPlaceholder: "dian@mitra.co.id",
      contactPhoneLabel: "Telepon",
      contactPhonePlaceholder: "+62-21-555-0199",
      contactPrimaryLabel: "Kontak utama",
      addContactButton: "Tambah kontak",
      addContactBusy: "Menambah kontak...",
      profileTitle: "Kelayakan perusahaan hukum saat ini",
      profileSupplierCheck: "Izinkan sebagai pemasok pada perusahaan ini",
      profileCustomerCheck: "Izinkan sebagai pelanggan pada perusahaan ini",
      profileTermsLabel: "Termin pembayaran (hari)",
      profileNotesLabel: "Catatan kebijakan perusahaan",
      profileNotesPlaceholder: "Contoh: pemasok resmi gudang Jakarta",
      saveProfileButton: "Simpan profil perusahaan",
      saveProfileBusy: "Menyimpan profil...",
      statusLabels: {
        ACTIVE: "Aktif",
        INACTIVE: "Nonaktif",
      },
      scopeLabels: {
        ALL_ENTITIES: "Semua perusahaan",
        RESTRICTED_ENTITIES: "Terbatas per perusahaan",
      },
      pkpLabels: {
        UNKNOWN: "Belum diketahui",
        PKP: "PKP (metadata)",
        NON_PKP: "Non-PKP",
      },
      contactRoleLabels: {
        COMMERCIAL: "Komersial / sales",
        BILLING: "Penagihan / pajak",
        RECEIVING_DISPATCH: "Gudang / penerimaan",
      },
      validation: {
        codeRequired: "Masukkan kode mitra (2–32 karakter huruf besar/angka).",
        legalNameRequired: "Masukkan nama badan hukum mitra.",
        roleRequired: "Pilih minimal satu peran: Pemasok atau Pelanggan.",
        contactNameRequired: "Masukkan nama kontak terlebih dahulu.",
        profileTermsInvalid: "Termin pembayaran harus bilangan bulat 0–365 hari.",
      },
      errors: {
        duplicate_partner_code: "Kode mitra sudah digunakan dalam tenant ini.",
        partner_role_incompatible: "Kelayakan perusahaan tidak boleh melampaui peran dasar mitra (Pemasok/Pelanggan).",
        concurrency_conflict: "Data mitra diubah pengguna lain. Muat ulang terlebih dahulu.",
        insufficient_entity_permission: "Anda tidak memiliki hak mengelola data mitra pada perusahaan ini.",
      },
    },
    catalog: {
      heading: "Katalog barang & satuan satuan",
      lead: "Kelola kamus satuan terukur, katalog barang tanpa saldo stok, faktor konversi desimal eksak, dan kelayakan per perusahaan.",
      backToEntity: "Ringkasan perusahaan",
      readOnlyNotice: "Mode baca saja: Anda dapat melihat katalog namun tidak memiliki hak mengubahnya.",
      uomCardTitle: "Kamus satuan ukur (satuan)",
      uomCodeLabel: "Kode satuan",
      uomCodePlaceholder: "CTN",
      uomNameLabel: "Nama satuan",
      uomNamePlaceholder: "Karton induk",
      uomScaleLabel: "Skala desimal",
      createUomButton: "Tambah satuan",
      createUomBusy: "Menyimpan satuan...",
      scaleDiscreteHint: "0 = diskrit utuh (seperti PCS); 1–6 = kontinu (seperti KG)",
      createItemCardTitle: "Daftarkan barang / jasa baru",
      itemCodeLabel: "Kode barang",
      itemCodePlaceholder: "ITM-KRD-01",
      itemNameLabel: "Nama barang / jasa",
      itemNamePlaceholder: "Kardus induk 60x40x40 cm",
      itemKindLabel: "Jenis item",
      baseUomLabel: "Satuan dasar (base)",
      purchaseUomLabel: "Satuan beli default",
      salesUomLabel: "Satuan jual default",
      scopeModeLabel: "Cakupan perusahaan",
      createItemButton: "Simpan item katalog",
      createItemBusy: "Menyimpan item...",
      filterCardTitle: "Cari & saring katalog",
      searchLabel: "Cari kode / nama barang",
      searchPlaceholder: "Contoh: ITM-PKG-001 atau karton",
      kindFilterLabel: "Jenis item",
      kindFilterAll: "Semua jenis",
      statusFilterLabel: "Status",
      statusFilterAll: "Semua status",
      eligibleOnlyLabel: "Hanya diizinkan di perusahaan ini",
      listCardTitle: "Daftar barang & satuan tenant",
      emptyList: "Tidak ada item katalog yang cocok dengan filter.",
      colItem: "Kode & nama item",
      colKind: "Jenis",
      colUoms: "Base · beli · jual",
      colEligibility: "Kebijakan perusahaan",
      colAction: "Status & rincian",
      inspectButton: "Kelola satuan & kebijakan",
      viewItemButton: "Lihat satuan & kebijakan",
      purchaseEligibleTag: "Beli diizinkan",
      salesEligibleTag: "Jual diizinkan",
      ineligibleTag: "Diblokir di perusahaan ini",
      detailCardTitle: "Konversi satuan eksak & kebijakan perusahaan",
      deactivateButton: "Nonaktifkan item",
      activateButton: "Aktifkan kembali",
      toggleScopeButton: "Terapkan mode cakupan",
      conversionsTitle: "Aturan konversi ke satuan dasar",
      baseImplicitNote: "Satuan dasar selalu bernilai faktor 1 secara implisit.",
      emptyConversions: "Belum ada satuan alternatif tambahan (menggunakan satuan dasar 1:1).",
      convUomLabel: "Satuan sumber",
      convFactorLabel: "Faktor ke satuan dasar",
      convFactorPlaceholder: "24",
      addConvButton: "Simpan konversi",
      addConvBusy: "Menyimpan...",
      converterTitle: "Uji konversi desimal eksak",
      converterUomLabel: "Dari satuan",
      converterQtyLabel: "Kuantitas sumber",
      converterQtyPlaceholder: "3",
      convertButton: "Hitung ke satuan dasar",
      convertBusy: "Menghitung...",
      convertResultLabel: "Hasil dasar eksak",
      convertRoundTripLabel: "Balik ke satuan asal",
      policyTitle: "Kebijakan penggunaan pada perusahaan ini",
      policyPurchaseCheck: "Izinkan pengadaan pada perusahaan ini",
      policySalesCheck: "Izinkan penjualan pada perusahaan ini",
      policyNotesLabel: "Catatan kebijakan",
      policyNotesPlaceholder: "Contoh: aktif untuk gudang Jakarta",
      savePolicyButton: "Simpan kebijakan perusahaan",
      savePolicyBusy: "Menyimpan kebijakan...",
      statusLabels: {
        ACTIVE: "Aktif",
        INACTIVE: "Nonaktif",
      },
      kindLabels: {
        STOCKED_GOOD: "Barang stok",
        NON_STOCK_SERVICE: "Jasa non-stok",
      },
      lotPolicyLabel: "Kebijakan pelacakan lot / batch",
      lotPolicyLabels: {
        NONE: "Tanpa pelacakan lot",
        OPTIONAL: "Lot opsional",
        REQUIRED: "Lot wajib",
      },
      updateLotPolicyButton: "Terapkan kebijakan lot",
      costingMethodLabel: "Metode penilaian persediaan",
      costingMovingAverage: "Rata-rata bergerak",
      costingFifo: "FIFO",
      costingStandard: "Biaya standar",
      costingMethodLocked: "Dikunci sejak mutasi bernilai pertama",
      applyCostingMethod: "Simpan metode",
      scopeLabels: {
        ALL_ENTITIES: "Semua perusahaan",
        RESTRICTED_ENTITIES: "Terbatas per perusahaan",
      },
      validation: {
        uomCodeRequired: "Masukkan kode satuan (1–16 karakter).",
        uomNameRequired: "Masukkan nama satuan ukur.",
        itemCodeRequired: "Masukkan kode barang (2–32 karakter).",
        itemNameRequired: "Masukkan nama barang.",
        factorInvalid: "Faktor konversi harus lebih besar dari nol.",
        quantityInvalid: "Masukkan kuantitas numerik lebih dari nol.",
      },
      errors: {
        duplicate_uom_code: "Kode satuan satuan sudah ada dalam tenant ini.",
        duplicate_item_code: "Kode item sudah digunakan dalam tenant ini.",
        base_uom_conversion_not_needed: "Satuan dasar selalu memiliki faktor konversi implisit 1.",
        fractional_discrete_base_quantity: "Kuantitas menghasilkan pecahan untuk satuan dasar diskrit (skala 0).",
        unsupported_uom_conversion: "Tidak ada konversi aktif antara item ini dan satuan tersebut.",
        concurrency_conflict: "Item diubah pengguna lain. Muat ulang terlebih dahulu.",
        insufficient_entity_permission: "Anda tidak memiliki hak mengelola katalog pada perusahaan ini.",
        unlotted_stock_prevents_required_lot_policy:
          "Saldo stok tanpa lot masih ada pada entitas aktif; kebijakan wajib lot ditolak.",
        non_stock_item_cannot_enable_lot_tracking: "Barang jasa non-stok tidak dapat mengaktifkan pelacakan lot.",
      },
    },
    finance: {
      heading: "Konfigurasi keuangan & jurnal buku besar",
      lead: "Bagan akun per perusahaan, periode fiskal, pemetaan subledger, kode pajak terkonfigurasi, dan posting jurnal seimbang yang tidak dapat diubah.",
      backToEntity: "Ringkasan perusahaan",
      readOnlyNotice: "Mode baca saja: Anda dapat melihat data keuangan namun tidak dapat mengubah konfigurasi atau memposting jurnal.",
      governanceNotice: "Pemberitahuan kebijakan pajak dan periode: tarif pajak masih berupa template yang dapat dikonfigurasi dan penomoran periode menunggu peninjauan bersama penasihat pajak.",
      errorBlockedAccount: "Akun: {account}.",
      tabJournals: "Jurnal & buku besar",
      tabCoaMappings: "Bagan akun & pemetaan",
      tabPeriodsTax: "Periode fiskal & pajak",
      composerTitle: "Ajukan jurnal seimbang",
      draftBadge: "Draf — belum diposting",
      postingDateLabel: "Tanggal posting",
      sourceKeyLabel: "Kunci sumber",
      sourceKeyPlaceholder: "manual:jrn-2026-11-01",
      memoLabel: "Uraian jurnal",
      memoPlaceholder: "Biaya operasional kantor Jakarta",
      lineAccountLabel: "Akun posting",
      lineDescLabel: "Keterangan baris",
      lineDescPlaceholder: "Detail pos",
      lineDebitLabel: "Debit (IDR)",
      lineCreditLabel: "Kredit (IDR)",
      addLineButton: "Tambah baris",
      removeLineLabel: "Hapus baris",
      totalDebitLabel: "Total debit",
      totalCreditLabel: "Total kredit",
      deltaLabel: "Selisih",
      balancedTag: "Seimbang (siap diajukan)",
      unbalancedTag: "Tidak seimbang",
      postJournalButton: "Ajukan jurnal",
      postJournalBusy: "Mengajukan jurnal...",
      ledgerTitle: "Daftar jurnal tercatat",
      searchPlaceholder: "Cari nomor jurnal, uraian, atau kunci sumber",
      periodFilterAll: "Semua periode",
      kindFilterAll: "Semua jenis",
      emptyJournals: "Belum ada jurnal yang cocok dengan saringan.",
      colJournalNumber: "Nomor & jenis",
      colDatePeriod: "Tanggal & periode",
      colDescriptionSource: "Uraian & sumber",
      colDebitCredit: "Debit / kredit (IDR)",
      colStateAction: "Status & rincian",
      linesUnitLabel: "baris",
      postedBadge: "Diposting",
      reversedBadge: "Telah dibalik",
      reversalEntryBadge: "Jurnal pembalik",
      manageButton: "Rincian & pembalik",
      viewOnlyButton: "Lihat baris & sumber",
      detailTitle: "Rincian baris & sumber jurnal",
      sourceTraceLabel: "Jejak sumber",
      payloadHashLabel: "Hash payload",
      viewOriginalJournalButton: "Lihat jurnal asal",
      viewReversalJournalButton: "Lihat jurnal pembalik",
      colLineAccount: "Akun",
      colLineMemo: "Keterangan",
      colLineDebit: "Debit (IDR)",
      colLineCredit: "Kredit (IDR)",
      reverseSectionTitle: "Pembalik kompensasi",
      reverseDateLabel: "Tanggal jurnal pembalik",
      reverseReasonLabel: "Alasan pembalikan tertulis",
      reverseReasonPlaceholder: "Koreksi salah akun beban operasional",
      reverseButton: "Posting jurnal pembalik",
      reverseBusy: "Memproses pembalikan...",
      coaTitle: "Bagan akun perusahaan (chart of accounts)",
      addAccountTitle: "Tambah akun buku besar baru",
      accountCodeLabel: "Kode akun",
      accountNameLabel: "Nama akun",
      accountTypeLabel: "Tipe akun",
      accountCategoryLabel: "Kategori",
      parentAccountLabel: "Akun induk",
      noParentOption: "Tanpa induk (top level)",
      allowPostingCheck: "Izinkan posting langsung (non-header)",
      controlAccountCheck: "Akun kontrol subledger",
      createAccountButton: "Simpan akun buku besar",
      createAccountBusy: "Menyimpan akun...",
      headerGroupTag: "Grup header",
      postableTag: "Bisa posting",
      controlTag: "Kontrol",
      deactivateAccountButton: "Nonaktifkan",
      activateAccountButton: "Aktifkan",
      mappingsTitle: "Pemetaan akun subledger wajib (13 tujuan)",
      colPurpose: "Tujuan posting",
      colMappedAccount: "Akun terpetakan",
      colMappingAction: "Aksi",
      saveMappingButton: "Simpan",
      periodsTitle: "Periode fiskal perusahaan",
      addPeriodTitle: "Buka periode fiskal baru",
      periodCodeLabel: "Kode periode",
      fiscalYearLabel: "Tahun fiskal",
      periodNumberLabel: "Periode ke-",
      startDateLabel: "Tanggal mulai",
      endDateLabel: "Tanggal selesai",
      createPeriodButton: "Buka periode baru",
      createPeriodBusy: "Membuka periode...",
      periodCloseStripTitle: "Kontrol penutupan periode",
      dateRangeMobileLabel: "Rentang tanggal",
      closePeriodNoteLabel: "Catatan penutupan",
      closePeriodNotePlaceholder: "Tutup buku bulanan",
      closePeriodButton: "Tutup periode",
      lockPeriodButton: "Kunci keras",
      taxCodesTitle: "Matriks kode pajak efektif-tanggal",
      addTaxCodeTitle: "Tambah kode pajak konfigurabel",
      taxCodeLabel: "Kode pajak",
      taxNameLabel: "Nama aturan pajak",
      taxFamilyLabel: "Jenis pajak",
      taxDirectionLabel: "Arah",
      taxTreatmentLabel: "Perlakuan",
      nominalRateLabel: "Tarif nominal (%)",
      dppNumeratorLabel: "Pembilang DPP",
      dppDenominatorLabel: "Penyebut DPP",
      effectiveFromLabel: "Berlaku sejak",
      taxAccountLabel: "Akun buku besar pajak",
      noAccountOption: "Tidak tertaut langsung",
      requiresEvidenceCheck: "Wajib bukti dokumen pajak",
      requiresNpwpCheck: "Wajib NPWP lawan transaksi",
      taxNoteLabel: "Catatan referensi aturan",
      createTaxButton: "Simpan kode pajak",
      createTaxBusy: "Menyimpan pajak...",
      taxPreviewTitle: "Uji evaluasi pajak eksplisit",
      selectTaxCodeOption: "— Pilih kode pajak secara eksplisit —",
      taxPreviewCodeLabel: "Pilih kode pajak (wajib eksplisit)",
      taxPreviewAmountLabel: "Nilai bruto transaksi (IDR)",
      taxPreviewDateLabel: "Tanggal transaksi",
      taxPreviewNpwpCheck: "Lawan transaksi memiliki NPWP valid",
      taxPreviewEvidenceCheck: "Bukti dokumen (faktur / fasilitas) tersedia",
      taxPreviewButton: "Hitung dasar & pajak",
      taxPreviewBusy: "Menghitung...",
      taxPreviewBaseLabel: "Dasar pengenaan pajak (DPP)",
      taxPreviewTaxLabel: "Nominal pajak",
      taxPreviewRateLabel: "Tarif efektif",
      taxPreviewBlockedLabel: "Pemblokiran kepatuhan",
      periodStatusLabels: {
        OPEN: "Terbuka",
        CLOSED: "Ditutup",
        LOCKED: "Terkunci",
      },
      accountTypeLabels: {
        ASSET: "Aset",
        LIABILITY: "Liabilitas",
        EQUITY: "Ekuitas",
        REVENUE: "Pendapatan",
        EXPENSE: "Beban",
      },
      normalBalanceLabels: {
        DEBIT: "Debit",
        CREDIT: "Kredit",
      },
      mappingPurposeLabels: {
        INVENTORY_ASSET: "Aset persediaan",
        GRNI_CLEARING: "Barang diterima belum ditagih",
        AP_TRADE_CONTROL: "Utang usaha",
        AR_TRADE_CONTROL: "Piutang usaha",
        PURCHASE_PRICE_VARIANCE: "Selisih harga beli",
        PPN_INPUT_TAX: "PPN masukan",
        PPN_OUTPUT_TAX: "PPN keluaran",
        PPH_WITHHOLDING_PAYABLE: "Utang pemotongan PPh",
        BANK_OUTBOUND_CLEARING: "Kliring bank keluar",
        BANK_MAIN_OPERATING: "Kas / bank utama",
        SALES_REVENUE_DEFAULT: "Pendapatan penjualan default",
        COGS_DEFAULT: "HPP / beban pokok default",
        RETAINED_EARNINGS: "Laba ditahan",
        UNBILLED_RECEIVABLE: "Piutang belum ditagih",
        DEFERRED_REVENUE: "Pendapatan diterima di muka",
        PREPAID_EXPENSE: "Beban dibayar di muka",
        INTERCOMPANY_DUE_FROM: "Piutang antar perusahaan",
        INTERCOMPANY_DUE_TO: "Utang antar perusahaan",
      },
      accountCategoryLabels: {
        HEADER_GROUP: "Grup header (Non-Posting)",
        UNBILLED_RECEIVABLE: "Piutang belum ditagih",
        DEFERRED_REVENUE: "Pendapatan diterima di muka",
        PREPAID_EXPENSE: "Beban dibayar di muka",
        INTERCOMPANY_DUE_FROM: "Piutang antar perusahaan",
        INTERCOMPANY_DUE_TO: "Utang antar perusahaan",
        CASH_BANK: "Kas & bank",
        BANK_OUTBOUND_CLEARING: "Kliring bank keluar",
        ACCOUNTS_RECEIVABLE: "Piutang usaha",
        INVENTORY_ASSET: "Persediaan",
        TAX_RECEIVABLE: "Pajak masukan",
        GRNI_ACCRUAL: "Akrual barang diterima belum ditagih",
        ACCOUNTS_PAYABLE: "Utang usaha",
        TAX_PAYABLE: "Utang pajak keluaran",
        WITHHOLDING_TAX_PAYABLE: "Utang pemotongan PPh",
        EQUITY_CAPITAL: "Modal / ekuitas",
        SALES_REVENUE: "Pendapatan penjualan",
        COGS_EXPENSE: "Beban pokok penjualan (HPP)",
        PURCHASE_PRICE_VARIANCE: "Selisih harga beli",
        OPERATING_EXPENSE: "Beban operasional",
        GENERAL: "Umum",
      },
      taxFamilyLabels: {
        PPN: "PPN (pajak pertambahan nilai)",
        PPH: "PPh (pajak penghasilan)",
      },
      taxDirectionLabels: {
        INPUT: "Masukan (input)",
        OUTPUT: "Keluaran (output)",
        WITHHOLDING: "Pemotongan (withholding)",
      },
      taxTreatmentLabels: {
        STANDARD_TAXABLE: "Tarif standar kena pajak",
        SPECIAL_DPP_11_12: "DPP nilai lain (11/12)",
        ZERO_RATED: "Tarif 0% / ekspor",
        EXEMPT: "Dibebaskan PPN",
        NOT_COLLECTED_FACILITY: "Tidak dipungut (fasilitas khusus)",
        WITHHOLDING_DEDUCTION: "Pemotongan PPh",
      },
      taxReviewLabels: {
        UNREVIEWED_CONFIGURABLE: "Template konfigurabel (menunggu peninjauan)",
        REVIEWED_INTERNAL: "Ditinjau internal",
      },
      fiscalYears: {
        title: "Tahun buku",
        intro: "Tahun buku = tahun kalender: 12 periode bulanan dan periode penyesuaian 13 bertanggal 31 Desember. Penutupan tahun memposting jurnal penutup ke Laba Ditahan.",
        createLabel: "Tahun buku baru",
        createButton: "Buat 13 periode",
        createBusy: "Membuat periode...",
        empty: "Belum ada tahun buku. Buat tahun buku untuk membuka periodenya.",
        colYear: "Tahun",
        colStatus: "Status",
        colPeriods: "Periode 1–12 ditutup",
        colAdjustment: "Periode 13",
        colClosing: "Jurnal penutup",
        colAction: "Aksi",
        statusOpen: "Terbuka",
        statusClosed: "Ditutup",
        adjustmentMissing: "Belum ada",
        closedBy: "Ditutup oleh",
        reopenedReason: "Dibuka kembali",
        readyToClose: "Siap ditutup",
        blockersLabel: "Belum bisa ditutup",
        closeNoteLabel: "Catatan penutupan tahun",
        closeButton: "Tutup tahun buku",
        closeBusy: "Menutup tahun...",
        closeHint: "Memerlukan verifikasi ulang identitas. Jurnal penutup diposting di periode 13 lalu periode 13 ditutup.",
        reopenReasonLabel: "Alasan membuka kembali",
        reopenButton: "Ajukan buka kembali tahun",
        reopenBusy: "Mengajukan...",
        reopenRequested: "Permintaan buka kembali tersimpan dan menunggu persetujuan di halaman Laporan.",
        softLocksLabel: "Kunci lunak",
        auditNumberLabel: "No. audit",
        lockAp: "Kunci A/P",
        lockAr: "Kunci A/R",
        lockAll: "Kunci semua",
        lockPermanent: "Kunci permanen",
        reopenReasonRequired: "Tuliskan alasan membuka kembali tahun buku.",
        yearInvalid: "Tahun buku harus antara 2000 dan 2100.",
        adjustmentTag: "Penyesuaian",
        blocker_fiscal_year_already_closed: "Tahun sudah ditutup",
        blocker_fiscal_year_periods_missing: "Ada periode 1–13 yang belum dibuat",
        blocker_fiscal_year_periods_not_closed: "Periode 1–12 belum semuanya ditutup",
        blocker_adjustment_period_not_open: "Periode 13 tidak terbuka",
        blocker_prior_fiscal_year_not_closed: "Tahun buku sebelumnya belum ditutup",
        blocker_retained_earnings_unmapped: "Akun laba ditahan belum dipetakan",
      },
      journalRequests: {
        sectionTitle: "Permintaan jurnal",
        sectionLead: "Permintaan menunggu persetujuan orang lain sebelum jurnal diposting.",
        referenceLabel: "Referensi",
        referencePlaceholder: "JRN-MANUAL-2026-11-001",
        autoReverseLabel: "Tanggal pembalikan otomatis (opsional)",
        autoReverseHint: "Kosongkan bila jurnal ini tidak dibalik otomatis pada periode berikutnya.",
        adjustmentPeriodLabel: "Posting ke periode penyesuaian (31 des)",
        adjustmentPeriodHint: "Hanya untuk koreksi akhir tahun bertanggal 31 Desember saat periode Desember sudah ditutup.",
        adjustmentPeriodTag: "Periode penyesuaian",
        submitButton: "Ajukan jurnal",
        submitBusy: "Mengajukan jurnal...",
        submittedNotice: "Permintaan jurnal tersimpan sebagai MENUNGGU. Orang lain yang memiliki izin persetujuan harus menyetujuinya sebelum jurnal diposting.",
        statusFilterAll: "Semua status",
        empty: "Belum ada permintaan jurnal yang cocok.",
        loading: "Memuat permintaan jurnal...",
        loadError: "Permintaan jurnal tidak dapat dimuat.",
        colReference: "Referensi",
        colKind: "Jenis",
        colPostingDate: "Tanggal",
        colAmount: "Jumlah",
        colStatus: "Status",
        colPreparer: "Penyusun",
        detailTitle: "Rincian permintaan jurnal",
        linesTitle: "Baris permintaan",
        decisionHistoryTitle: "Riwayat keputusan",
        preparedByLabel: "Disusun oleh",
        decidedByLabel: "Diputuskan oleh",
        noDecision: "Belum ada keputusan.",
        approveButton: "Setujui",
        rejectButton: "Tolak",
        cancelButton: "Batalkan permintaan",
        approveNoteLabel: "Catatan keputusan (opsional untuk setuju, wajib untuk menolak)",
        rejectReasonLabel: "Alasan penolakan (wajib)",
        decisionBusy: "Memproses keputusan...",
        cancelBusy: "Membatalkan...",
        preparerSelfApprovalNotice: "Anda menyusun permintaan ini. Penyusun tidak boleh menyetujui permintaannya sendiri; persetujuan harus diberikan orang lain.",
        requestedByUnknown: "Pengguna penyusun",
        kindStandard: "Standar",
        kindReversal: "Pembalikan",
        statusPending: "Menunggu",
        statusApproved: "Disetujui",
        statusRejected: "Ditolak",
        statusCancelled: "Dibatalkan",
        postedJournalLabel: "Jurnal terposting",
        autoReversalJournalLabel: "Jurnal pembalik otomatis",
        reversalOfJournalLabel: "Membalik jurnal",
        viewPostedJournal: "Lihat jurnal",
        requestReversalTitle: "Ajukan pembalikan",
        requestReversalButton: "Ajukan pembalikan",
        requestReversalBusy: "Mengajukan pembalikan...",
        reversalRequestNotice: "Permintaan pembalikan tersimpan sebagai MENUNGGU dan harus disetujui orang lain.",
        subledgerReversalNotice: "Jurnal subledger dibalik dari dokumen pemiliknya, bukan dari jurnal manual.",
      },
      validation: {
        memoRequired: "Masukkan uraian jurnal.",
        sourceKeyRequired: "Masukkan kunci sumber.",
        postingDateRequired: "Pilih tanggal posting.",
        accountCodeRequired: "Masukkan kode akun (2–32 karakter).",
        accountNameRequired: "Masukkan nama akun buku besar.",
        periodCodeRequired: "Masukkan kode periode (contoh 2026-12).",
        periodYearInvalid: "Tahun fiskal harus antara 2000 dan 2100.",
        periodNumberInvalid: "Nomor periode harus antara 1 dan 13.",
        periodDatesInvalid: "Tanggal selesai harus sama atau setelah tanggal mulai.",
        taxCodeRequired: "Masukkan kode pajak (2–32 karakter).",
        taxNameRequired: "Masukkan nama aturan pajak.",
        taxRateInvalid: "Tarif pajak nominal harus antara 0% dan 100%.",
        taxDppInvalid: "Pembilang DPP harus >= 1 dan <= penyebut DPP.",
        taxEffDateRequired: "Pilih tanggal mulai berlaku kode pajak.",
        taxPreviewAmountInvalid: "Nilai bruto transaksi harus lebih besar dari 0.",
        reversalDateRequired: "Pilih tanggal posting pembalikan.",
        reversalReasonRequired: "Tuliskan alasan pembalikan jurnal.",
      },
      errors: {
        unbalanced_journal: "Jurnal tidak seimbang: Total Debit harus persis sama dengan Total Kredit.",
        invalid_journal_lines: "Minimal 2 baris valid dengan Debit atau Kredit positif satu sisi.",
        unsupported_currency_mvp: "Saat ini pembukuan MVP hanya mendukung mata uang fungsional perusahaan.",
        period_not_found_for_date: "Tidak ada periode fiskal yang mencakup tanggal posting tersebut.",
        period_closed: "Periode fiskal sudah ditutup atau dikunci dan menolak posting baru.",
        duplicate_posting_source_conflict: "Kunci sumber ini sudah digunakan pada jurnal dengan muatan berbeda.",
        account_not_postable: "Akun grup header atau non-posting tidak dapat menerima baris jurnal atau pemetaan.",
        account_inactive: "Akun buku besar berstatus nonaktif dan tidak boleh digunakan.",
        foreign_or_missing_account: "Akun buku besar tidak ditemukan dalam perusahaan hukum ini.",
        mapping_account_type_mismatch: "Tipe akun buku besar tidak sesuai dengan aturan tujuan pemetaan.",
        gl_account_code_conflict: "Kode akun buku besar sudah digunakan dalam perusahaan hukum ini.",
        overlapping_period_dates: "Rentang tanggal periode bertumpuk dengan periode lain.",
        financial_period_conflict: "Kode atau nomor periode fiskal sudah terdaftar.",
        period_not_open: "Periode ini sudah ditutup.",
        journal_already_reversed: "Jurnal ini sudah memiliki jurnal pembalik kompensasi.",
        cannot_reverse_reversal_journal: "Jurnal pembalik tidak dapat dibalik ulang.",
        explicit_tax_code_required: "Kode pajak harus dipilih secara eksplisit.",
        tax_code_not_effective_on_date: "Kode pajak tidak aktif atau di luar tanggal efektif.",
        tax_code_conflict: "Kode pajak dengan tanggal efektif tersebut sudah ada.",
        control_account_manual_posting_blocked: "Akun kontrol subledger tidak boleh diposting melalui jurnal manual. Gunakan dokumen subledger pemiliknya.",
        four_eyes_violation: "Penyusun tidak boleh menyetujui permintaannya sendiri. Minta persetujuan orang lain.",
        journal_request_reference_conflict: "Referensi ini sudah dipakai oleh permintaan jurnal aktif lain.",
        journal_request_already_decided: "Permintaan jurnal ini sudah diputuskan. Muat ulang rinciannya.",
        journal_reversal_request_pending: "Sudah ada permintaan pembalikan yang menunggu untuk jurnal ini.",
        subledger_journal_reversal_blocked: "Jurnal subledger harus dibalik dari dokumen pemiliknya.",
        insufficient_entity_permission: "Anda tidak memiliki izin keuangan yang diperlukan pada perusahaan ini.",
        fiscal_year_already_closed: "Tahun buku ini sudah ditutup.",
        fiscal_year_periods_missing: "Buat seluruh periode 1–13 sebelum menutup tahun buku.",
        fiscal_year_periods_not_closed: "Tutup periode 1–12 terlebih dahulu.",
        adjustment_period_not_open: "Periode penyesuaian 13 harus terbuka untuk penutupan tahun.",
        prior_fiscal_year_not_closed: "Tutup tahun buku sebelumnya terlebih dahulu.",
        retained_earnings_unmapped: "Petakan akun Laba Ditahan sebelum menutup tahun buku.",
        fiscal_year_reopen_reason_required: "Tuliskan alasan membuka kembali tahun buku.",
        fiscal_year_not_closed: "Tahun buku ini belum ditutup.",
        prior_period_not_closed: "Tutup periode sebelumnya terlebih dahulu.",
        dispatched_uninvoiced_unacknowledged: "Tinjau daftar pengiriman yang belum difakturkan di Laporan sebelum menutup.",
        recognition_required: "Bukukan pengakuan yang jatuh tempo sebelum menutup periode.",
        reopen_request_pending: "Sudah ada permintaan buka kembali yang menunggu.",
        period_soft_locked: "Periode dikunci untuk area ini; posting memerlukan izin pengecualian kunci.",
        period_must_be_closed_before_lock: "Tutup periode terlebih dahulu sebelum mengunci permanen.",
        fiscal_year_closed: "Tahun buku sudah ditutup; buka kembali tahun bukunya, bukan periodenya.",
        next_fiscal_year_closed: "Tahun buku berikutnya sudah ditutup; buka kembali tahun itu terlebih dahulu.",
        period_locked_reopen_blocked: "Periode terkunci permanen dan tidak dapat dibuka kembali.",
        fiscal_year_period_shape_conflict: "Ada periode tahun lain yang bertumpuk dengan tahun kalender ini.",
        invalid_fiscal_year: "Tahun buku harus antara 2000 dan 2100.",
        adjustment_period_date_invalid: "Posting ke periode penyesuaian harus bertanggal 31 Desember.",
        period_balance_projection_mismatch: "Saldo periode tidak cocok dengan baris jurnal; penutupan diblokir. Hubungi administrator.",
        period_close_control_variance: "Ada selisih akun kontrol terhadap subledger; selesaikan sebelum menutup.",
        trial_balance_unbalanced: "Neraca saldo tidak seimbang; penutupan diblokir.",
        step_up_required: "Verifikasi ulang identitas Anda, lalu ulangi aksi ini.",
      },
    },
    procurement: {
      pageTitle: "Pesanan pembelian",
      backToOverview: "Ringkasan perusahaan",
      loadErrorTitle: "Gagal memuat modul pengadaan & PO",
      retryButton: "Coba muat ulang",
      readOnlyBanner: "Mode baca saja: Anda dapat melihat data pengadaan namun tidak dapat membuat draf, revisi, atau memberikan persetujuan.",
      governanceNotice: "Barang yang datang harus sesuai jumlah pesanan, dan setiap pesanan pembelian harus disetujui orang kedua.",
      tabListLabel: "Navigasi pesanan pembelian",
      tabs: {
        list: "Pesanan pembelian",
        editor: "Buat atau ubah draf",
      },
      searchPlaceholder: "Cari nomor pesanan, draf, atau lokasi pengiriman",
      allStatusesOption: "Semua status",
      poListHeading: "Semua pesanan pembelian",
      emptyList: "Tidak ada pesanan pembelian yang cocok dengan filter ini.",
      colPoNumber: "Pesanan",
      colSupplier: "Pemasok dan pengiriman",
      colDates: "Tanggal dan termin",
      colRevision: "Versi",
      colTotals: "Total dan kuantitas",
      colStatus: "Status",
      colAction: "Aksi",
      orderDateShort: "Tgl order",
      expectedDateShort: "Estimasi tiba",
      revisionPrefix: "Versi",
      openDraftBadge: "Ada revisi terbuka",
      openQtySuffix: "terbuka",
      manageActionButton: "Buka",
      pendingSelfActionButton: "Lihat",
      reviewActionButton: "Tinjau",
      readOnlyActionButton: "Lihat",
      selectPoPrompt: "Pilih baris pesanan pembelian di atas untuk melihat versi, perbandingan perubahan, dan kontrol komitmen.",
      detailHeadingPrefix: "Pesanan pembelian",
      snapshotHashLabel: "Hash versi:",
      destinationLabel: "Dikirim ke:",
      termsLabel: "Termin pembayaran:",
      termsDaysSuffix: "hari",
      toleranceLabel: "Kebijakan Toleransi:",
      createdByLabel: "Dibuat oleh:",
      submittedByLabel: "Diajukan oleh:",
      decidedByLabel: "Diputuskan oleh:",
      changeReasonLabel: "Alasan Perubahan Revisi:",
      notesLabel: "Catatan Komersial:",
      commitmentHeading: "Progres penerimaan",
      orderedBaseLabel: "Dipesan",
      acceptedBaseLabel: "Diterima ke stok",
      remainingOpenLabel: "Belum diterima",
      receivingProgressLabel: "Progres",
      downstreamRefsLabel: "Dokumen terkait:",
      revisionHistoryLabel: "Versi",
      frozenBadge: "Terkunci",
      editableBadge: "Draf",
      lineTableHeading: "Baris",
      colLineNo: "#",
      colItem: "Barang",
      colQtyUom: "Kuantitas",
      colBaseConversion: "Satuan dasar",
      colUnitPrice: "Harga satuan",
      colTax: "Pajak",
      colLineTotal: "Subtotal",
      subtotalLabel: "Subtotal:",
      ppnTotalLabel: "PPN:",
      whtTotalLabel: "Estimasi PPh potong:",
      grandTotalLabel: "Total:",
      diffHeading: "Perbandingan perubahan revisi",
      diffHeaderTitle: "Perubahan header komersial",
      diffLinesTitle: "Perbandingan baris item (per kunci silsilah)",
      diffTotalDeltaLabel: "Selisih Nilai Bruto:",
      diffBaseQtyDeltaLabel: "Selisih Qty Dasar:",
      diffNoHeaderChanges: "Tidak ada perubahan kolom header komersial dibanding revisi acuan.",
      colDiffLineKey: "Kunci baris",
      colDiffChange: "Status ubah",
      colDiffPrevious: "Nilai acuan sebelumnya",
      colDiffCurrent: "Nilai revisi ini",
      colDiffSubtotal: "Perubahan subtotal",
      stickyBarHeading: "Persetujuan dan perubahan",
      selfApprovalBlockedBanner: "Kontrol persetujuan independen: Anda adalah pengaju revisi ini sehingga tombol persetujuan dikunci otomatis. Minta pejabat penyetuju independen lain untuk memutuskan.",
      pendingApprovalNote: "Revisi telah dibekukan permanen menunggu keputusan persetujuan penyetuju kedua.",
      decisionReasonLabel: "Catatan keputusan persetujuan / penolakan",
      decisionReasonPlaceholder: "Harga & termin diverifikasi",
      approveRevisionButton: "Setujui revisi PO",
      approveRevisionBusy: "Menyetujui...",
      rejectRevisionButton: "Tolak revisi",
      rejectRevisionBusy: "Menolak...",
      editDraftButton: "Lanjut edit draf",
      submitRevisionButton: "Bekukan & ajukan persetujuan",
      submitRevisionBusy: "Mengajukan...",
      amendmentHeading: "Buat revisi baru dari PO disetujui",
      amendmentReasonLabel: "Alasan revisi / perubahan termin",
      amendmentReasonPlaceholder: "Alasan penyesuaian harga / qty",
      createAmendmentButton: "Ubah pesanan yang disetujui",
      createAmendmentBusy: "Membuat Revisi...",
      shortCloseHeading: "Tutup sisa komitmen resmi (Short-Close)",
      closeReasonLabel: "Alasan penutupan komitmen",
      closeReasonPlaceholder: "Contoh: sisa barang dibatalkan supplier berdasarkan kesepakatan",
      shortCloseButton: "Tutup sisa kuantitas",
      shortCloseBusy: "Menutup...",
      cancelPoHeading: "Batalkan pesanan pembelian (tanpa penerimaan)",
      cancelReasonLabel: "Alasan pembatalan PO",
      cancelReasonPlaceholder: "Contoh: dibatalkan sebelum ada kedatangan gudang",
      cancelPoButton: "Batalkan PO",
      cancelPoBusy: "Membatalkan...",
      cancelBlockedNote: "PO sudah memiliki referensi penerimaan/hilir dan tidak boleh dibatalkan atau dihapus; gunakan Penutupan Sisa Komitmen (Short-Close).",
      terminalPoControlNote: "Komitmen pesanan pembelian ini sudah berada pada status akhir (Ditutup / Dibatalkan); versi terkunci permanen dan tidak ada tindakan perubahan lebih lanjut.",
      editorCreateTitle: "Susun draf pesanan pembelian baru",
      editorEditDraftTitle: "Ubah draf revisi pesanan pembelian",
      supplierLabel: "Pemasok layak perusahaan",
      selectSupplierOption: "— pilih pemasok aktif —",
      orderDateLabel: "Tanggal order",
      expectedDateLabel: "Estimasi tiba",
      destinationInputLabel: "Tujuan pengiriman (gudang / lokasi)",
      destinationPlaceholder: "Gudang pusat Jakarta",
      termsInputLabel: "Termin pembayaran (hari)",
      toleranceSelectLabel: "Kebijakan toleransi lebih",
      editorNotesLabel: "Catatan komersial PO",
      editorNotesPlaceholder: "Instruksi pengiriman, syarat garansi, atau referensi penawaran",
      editorChangeReasonLabel: "Alasan perubahan revisi",
      editorChangeReasonPlaceholder: "Ringkas perubahan harga, qty, atau jadwal pengiriman",
      linesSectionHeading: "Daftar baris pembelian (konversi satuan & pajak eksplisit)",
      addLineButton: "Tambah baris item",
      removeLineButton: "Hapus baris",
      lineItemLabel: "Item katalog",
      selectItemOption: "— pilih item layak beli —",
      lineUomLabel: "Satuan beli (satuan)",
      lineQtyLabel: "Kuantitas order",
      linePriceLabel: "Harga satuan (IDR)",
      lineTaxLabel: "Kode pajak",
      noTaxOption: "Tanpa pajak",
      lineDescLabel: "Keterangan baris",
      lineDescPlaceholder: "Detail pos atau ukuran kemasan",
      linePreviewBasePrefix: "Basis Stok:",
      linePreviewTaxPrefix: "Pajak:",
      od01NoticeLine: "Toleransi kelebihan kirim dikunci 0% pada setiap baris.",
      saveDraftOnlyButton: "Simpan sebagai draf",
      saveAndSubmitButton: "Simpan & ajukan persetujuan",
      editorBusy: "Memproses PO...",
      cancelEditorButton: "Kembali ke daftar PO",
      poStatusLabels: {
        DRAFT: "Draf",
        PENDING_APPROVAL: "Menunggu persetujuan",
        APPROVED: "Disetujui",
        CLOSED: "Ditutup",
        CANCELLED: "Dibatalkan",
      },
      revisionStatusLabels: {
        DRAFT: "Draf",
        PENDING_APPROVAL: "Menunggu persetujuan",
        APPROVED: "Disetujui",
        REJECTED: "Ditolak",
        SUPERSEDED: "Digantikan",
        CANCELLED: "Dibatalkan",
      },
      receivingProgressLabels: {
        NOT_APPLICABLE: "Belum berlaku",
        NOT_RECEIVED: "Belum diterima",
        PARTIALLY_RECEIVED: "Diterima sebagian",
        FULLY_RECEIVED: "Diterima penuh",
        SHORT_CLOSED: "Ditutup lebih awal",
      },
      diffChangeLabels: {
        ADDED: "Ditambahkan",
        MODIFIED: "Diubah",
        REMOVED: "Dihapus",
        UNCHANGED: "Tetap",
      },
      headerFieldLabels: {
        supplier: "Pemasok",
        orderDate: "Tanggal order",
        expectedDeliveryDate: "Estimasi tiba",
        deliveryDestination: "Tujuan pengiriman",
        paymentTermsDays: "Termin (hari)",
      },
      itemKindLabels: {
        STOCKED_GOOD: "Barang persediaan",
        NON_STOCK_SERVICE: "Jasa / Non-Stok",
      },
      validation: {
        supplierRequired: "Pilih pemasok aktif yang layak untuk perusahaan ini.",
        orderDateRequired: "Tentukan tanggal pesanan pembelian.",
        expectedDateBeforeOrder: "Tanggal estimasi tiba tidak boleh sebelum tanggal order.",
        destinationRequired: "Masukkan gudang atau alamat tujuan pengiriman.",
        paymentTermsInvalid: "Termin pembayaran harus bilangan bulat antara 0 dan 365 hari.",
        linesRequired: "Tambahkan minimal satu baris item pembelian yang valid.",
        lineItemRequired: "Setiap baris harus memilih item katalog.",
        lineQtyInvalid: "Kuantitas pembelian harus lebih besar dari nol.",
        linePriceInvalid: "Harga satuan harus lebih besar dari nol.",
        decisionReasonRequired: "Tuliskan alasan persetujuan atau penolakan penyetuju kedua.",
        amendmentReasonRequired: "Tuliskan alasan pembuatan revisi baru.",
        closeReasonRequired: "Tuliskan alasan penutupan sisa komitmen PO.",
        cancelReasonRequired: "Tuliskan alasan pembatalan PO.",
      },
      errors: {
        supplier_not_eligible_for_entity: "Pemasok nonaktif atau dibatasi agar tidak digunakan pada perusahaan hukum ini.",
        item_not_eligible_for_entity_purchase: "Item tidak aktif atau tidak diizinkan untuk pembelian di perusahaan ini.",
        unsupported_uom_conversion: "Satuan beli tidak memiliki konversi aktif untuk item yang dipilih.",
        fractional_discrete_base_quantity: "Kuantitas satuan dasar diskrit menghasilkan pecahan desimal yang tidak diizinkan.",
        od01_overdelivery_tolerance_blocked: "Toleransi lebih atau kelebihan kirim tanpa batas diblokir sampai kebijakannya disetujui.",
        four_eyes_self_approval_forbidden: "Persetujuan independen melarang pengaju menyetujui atau memutuskan revisinya sendiri.",
        approval_already_decided: "Permintaan persetujuan revisi PO ini sudah diputuskan sebelumnya.",
        po_revision_frozen_immutable: "Versi ini sudah terkunci permanen; buat revisi baru untuk mengubah ketentuan.",
        po_has_downstream_references: "PO sudah memiliki referensi hilir dan tidak dapat dibatalkan; gunakan Short-Close.",
        po_has_open_revision_before_close: "Putuskan atau tutup revisi terbuka sebelum menutup sisa komitmen PO.",
        po_open_revision_exists: "Sudah ada revisi draf atau menunggu persetujuan yang masih terbuka pada PO ini.",
        duplicate_po_number: "Nomor PO tersebut sudah terdaftar pada perusahaan hukum ini.",
        po_delete_forbidden: "Dokumen PO tidak boleh dihapus dari basis data; gunakan Batal atau Short-Close.",
        counterparty_npwp_required_for_rate: "Kode pajak terpilih mewajibkan NPWP pemasok yang valid.",
        tax_code_not_effective_on_date: "Kode pajak tidak aktif pada tanggal order yang dipilih.",
        insufficient_entity_permission: "Anda tidak memiliki izin pengadaan atau persetujuan yang diperlukan di perusahaan ini.",
      },
    },
    receiving: {
      pageTitle: "Penerimaan barang",
      backToOverview: "Ringkasan perusahaan",
      loadErrorTitle: "Gagal memuat modul penerimaan dermaga",
      retryButton: "Muat ulang data",
      readOnlyBanner:
        "Mode baca saja: Akun Anda dapat memantau dokumen kedatangan dan riwayat pemeriksaan dermaga tanpa izin pencatatan atau pelepasan.",
      gateOneZeroValuationBanner:
        "Barang di dermaga belum menjadi stok. Barang ditambahkan ke stok dan dinilai setelah diterima.",
      od01PolicyBanner:
        "Kelebihan kirim tetap di dermaga sampai pesanan pembelian diubah.",
      tabListLabel: "Navigasi penerimaan dermaga",
      tabs: {
        ledger: "Penerimaan",
        arrival: "Catat kedatangan",
      },
      stats: {
        totalReceipts: "Penerimaan",
        deliveredBase: "Tiba",
        heldBase: "Ditahan",
        releasedBase: "Siap diterima",
        rejectedBase: "Ditolak",
        linkedGlJournals: "Jurnal buku besar terbentuk",
      },
      filterSearchLabel: "Cari GRN, PO, surat jalan, pemasok",
      filterSearchPlaceholder: "Cari penerimaan, pesanan, atau surat jalan",
      filterStatusLabel: "Filter status GRN",
      allStatusesOption: "Semua status",
      refreshButton: "Segarkan",
      registerCardTitle: "Kedatangan barang",
      emptyLedgerTitle: "Belum ada penerimaan dermaga",
      emptyLedgerBody:
        "Belum ada dokumen penerimaan fisik pada entitas ini. Catat kedatangan PO yang telah disetujui pada tab Catat Kedatangan di Dermaga.",
      colReceipt: "Penerimaan",
      colPoAndSupplier: "Pesanan pembelian dan pemasok",
      colStationAndDate: "Dermaga dan tanggal",
      colQuantities: "Kuantitas",
      colStatus: "Status",
      colAction: "Aksi",
      openDetailButton: "Buka",
      activeDetailButton: "Sedang dibuka",
      arrivalCardTitle: "Catat kedatangan fisik di dermaga",
      arrivalNoEligiblePosTitle: "Tidak ada PO disetujui yang layak diterima",
      arrivalNoEligiblePosBody:
        "Penerimaan di dermaga hanya terbuka bagi PO dengan revisi yang telah disetujui serta memiliki baris barang persediaan.",
      arrivalOpenPoModuleHint: "Pastikan PO telah disetujui pada menu Pengadaan terlebih dahulu.",
      poSelectorLabel: "Pilih PO disetujui",
      poSelectorPlaceholder: "Pilih PO yang dikirim pemasok...",
      deliveryNoteLabel: "Nomor surat jalan pemasok",
      deliveryNotePlaceholder: "Contoh: SJ-2026-1118-01",
      receivedDateLabel: "Tanggal kedatangan",
      receivingStationLabel: "Dermaga / stasiun penerimaan",
      receivingStationPlaceholder: "Contoh: dermaga utama Jakarta · pintu 2",
      vehicleRefLabel: "Kendaraan / nomor segel (opsional)",
      vehicleRefPlaceholder: "Contoh: B 9104 UX · segel A-09",
      documentRefLabel: "Referensi dokumen surat jalan (opsional)",
      documentRefPlaceholder: "Contoh: SCAN-SJ-001.pdf",
      arrivalNotesLabel: "Catatan kedatangan dermaga (opsional)",
      arrivalNotesPlaceholder: "Contoh: kedatangan parsial gelombang 1, segel baik",
      arrivalLinesHeading: "Baris barang PO & kuantitas tiba di dermaga",
      colPoLine: "Baris & item stok",
      colOrderedRemaining: "Komitmen & sisa PO",
      colDeliveredQty: "Tiba fisik & satuan satuan",
      colArrivalFlags: "Penanda awal & alasan",
      deliveredQtyPlaceholder: "0",
      uomSelectLabel: "Satuan satuan",
      flagForInspectionLabel: "Tahan sementara untuk pemeriksaan fisik awal di dermaga",
      discrepancyReasonLabel: "Kode alasan selisih / kondisi",
      discrepancyNotesPlaceholder: "Catatan selisih atau kerusakan kemasan...",
      conditionEvidencePlaceholder: "Ref bukti foto / berita acara...",
      arrivalConvertedBasePrefix: "Konversi satuan dasar",
      arrivalOd01ExcessPreview:
        "Peringatan kelebihan kirim: total tiba melebihi sisa komitmen PO sebesar {excess} {uom}. Bagian berlebih harus ditahan di dermaga atau ditolak tanpa nilai saat pemeriksaan.",
      submitArrivalButton: "Catat kedatangan di dermaga (tanpa valuasi)",
      submitArrivalBusy: "Menyimpan kedatangan...",
      arrivalSuccessPrefix: "Penerimaan dermaga berhasil dicatat:",
      arrivalReplaySuffix: "(Pengulangan aman — tidak ada duplikasi)",
      detailCardTitle: "Rincian GRN & pemeriksaan kustodi dermaga",
      loadingDetail: "Memuat rincian penerimaan...",
      selectReceiptPromptTitle: "Pilih dokumen GRN",
      selectReceiptPromptBody:
        "Pilih baris pada Daftar Kedatangan Dermaga untuk melihat komposisi kuantitas dasar, melakukan pemeriksaan fisik, dan mengaudit riwayat pelepasan ke penerimaan bernilai.",
      fieldReceiptNumber: "Nomor penerimaan (GRN)",
      fieldPoRef: "Referensi PO terkunci",
      fieldSupplier: "Pemasok tercatat",
      fieldDeliveryNote: "Nomor surat jalan",
      fieldStation: "Dermaga & tanggal",
      fieldVehicleRef: "Kendaraan / segel",
      fieldDocumentRef: "Dokumen bukti",
      fieldFinancialPosting: "Dampak akuntansi kedatangan",
      noGlPostingBadge: "Tanpa posting buku besar",
      fieldReceivedBy: "Dicatat oleh",
      fieldLineCustody: "Kustodi & konservasi kuantitas per baris barang",
      colCustodyLine: "Baris barang & satuan",
      colBaseSplit: "Tiba / menunggu / ditahan / dirilis / ditolak",
      colValuedAccepted: "Diterima bernilai",
      colOd01Excess: "Batas & kelebihan kirim",
      dockCheckFormHeading: "Perbarui pemeriksaan & disposisi dermaga",
      dockCheckReadOnlyNote:
        "Akun Anda berada dalam mode baca saja sehingga perubahan disposisi kustodi tidak tersedia.",
      conservationFormulaLabel: "Jumlah selalu seimbang: menunggu + ditahan + dilepas + ditolak = tiba",
      conservationBalancedTag: "Seimbang dengan fisik tiba",
      conservationMismatchTag: "Harus sama dengan total tiba",
      od01CapLabel: "Batas maksimum rilis PO",
      excessDeliveryLabel: "Kelebihan kirim",
      od01CapExceededTag: "Melebihi batas PO — wajib ditahan atau amandemen PO terlebih dahulu",
      presetReleaseWithinCap: "Lepas sesuai batas PO",
      presetHoldAll: "Tahan semua",
      presetRejectAll: "Tolak tanpa nilai",
      pendingQtyLabel: "Menunggu cek (pending)",
      heldQtyLabel: "Ditahan dermaga (held)",
      releasedQtyLabel: "Siap diterima sebagai stok",
      rejectedQtyLabel: "Ditolak tanpa nilai (rejected)",
      inspectionNotesLabel: "Catatan pemeriksaan dermaga",
      inspectionNotesPlaceholder: "Contoh: 4 PCS kemasan penyok ditolak; 20 PCS lolos fisik",
      evidenceRefLabel: "Referensi bukti / berita acara (opsional)",
      evidenceRefPlaceholder: "Contoh: BA-QC-019",
      submitDockCheckButton: "Simpan hasil pemeriksaan dermaga",
      submitDockCheckBusy: "Memperbarui kustodi...",
      dockCheckSuccessBanner: "Status kustodi dermaga dan jejak audit berhasil diperbarui tanpa pembukuan.",
      historyCardTitle: "Riwayat pemeriksaan dermaga",
      emptyHistoryBody: "Belum ada catatan pemeriksaan lanjutan setelah kedatangan awal.",
      colCheckedAt: "Waktu pemeriksaan (WIB)",
      colTransition: "Transisi status kustodi",
      colSplitSnapshot: "Pembagian (satuan dasar)",
      colReasonAndActor: "Alasan, catatan & pemeriksa",
      receiptStatusLabels: {
        ARRIVED: "Tiba di dermaga",
        IN_DOCK_INSPECTION: "Dalam pemeriksaan dermaga",
        RELEASED_FOR_ACCEPTANCE: "Siap diterima sebagai stok",
        PARTIALLY_ACCEPTED: "Sebagian diterima (bernilai)",
        VALUED_ACCEPTED: "Masuk stok",
        FULLY_REJECTED_UNVALUED: "Ditolak penuh (tanpa nilai)",
      },
      custodyStatusLabels: {
        ARRIVED: "Tiba di dermaga",
        DOCK_CHECK_PENDING: "Menunggu cek fisik",
        DOCK_HELD: "Ditahan di dermaga",
        DOCK_REJECTED: "Ditolak tanpa nilai",
        DOCK_RELEASED: "Siap diterima sebagai stok",
      },
      discrepancyReasonLabels: {
        NONE: "Sesuai / tanpa selisih",
        DAMAGED_PACKAGING: "Kemasan rusak / penyok",
        WET_OR_DEFECTIVE_GOODS: "Barang basah / cacat fisik",
        OVERDELIVERY_OD01_HOLD: "Kelebihan kirim ditahan di dermaga",
        WRONG_ITEM_OR_SPEC: "Barang / spesifikasi tidak sesuai",
        MISSING_SUPPLIER_DOCS: "Dokumen pemasok tidak lengkap",
      },
      defaultReceivingStation: "Dermaga utama",
      hashPrefix: "Hash:",
      remainingCapPrefix: "Sisa batas",
      capPrefix: "Batas",
      discrepancyNotesLabel: "Catatan selisih / kemasan (opsional)",
      conditionEvidenceLabel: "Ref bukti / foto (opsional)",
      splitCodes: {
        delivered: "terkirim",
        pending: "menunggu",
        held: "ditahan",
        released: "dilepas",
        rejected: "ditolak",
      },
      stockStatusLabels: {
        UNRESTRICTED: "Bebas pakai",
        QUALITY_INSPECTION: "Dalam inspeksi mutu",
        BLOCKED: "Stok diblokir (blocked)",
      },
      gate2: {
        sectionTitle: "Penerimaan stok bernilai — valuasi rata-rata bergerak & akrual",
        od04Notice:
          "Penerimaan barang bernilai memposting persediaan dan akrual barang diterima belum ditagih dalam satu transaksi, lalu menghitung ulang biaya rata-rata bergerak secara presisi.",
        readOnlyPermissionNote:
          "Akun Anda belum memiliki izin receiving.accept pada entitas ini; pratinjau valuasi tersedia dalam mode baca.",
        acceptanceDateLabel: "Tanggal posting penerimaan bernilai",
        stockStatusLabel: "Status ketersediaan stok tujuan",
        notesLabel: "Catatan penerimaan bernilai (opsional)",
        notesPlaceholder: "Contoh: batch 2 diterima di gudang utama",
        colItem: "Baris & barang (satuan dasar)",
        colReleasedRemaining: "Sisa rilis dermaga",
        colAcceptQty: "Kuantitas diterima (dasar)",
        previewButton: "Hitung pratinjau valuasi & buku besar",
        previewBusy: "Menghitung pratinjau...",
        confirmButton: "Konfirmasi penerimaan bernilai",
        confirmBusy: "Membukukan persediaan & akrual...",
        previewStaleNotice:
          "Angka atau tanggal berubah. Hitung ulang pratinjau sebelum melakukan posting permanen.",
        previewCardTitle: "Pratinjau dampak Rata-Rata bergerak & jurnal buku besar",
        colPrevCost: "Saldo / HPP sebelum",
        colProjectedCost: "Saldo / HPP proyeksi",
        colAcceptedAmt: "Nilai diterima (IDR)",
        journalPreviewTitle: "Pratinjau jurnal seimbang",
        sideLabels: {
          DEBIT: "Debit",
          CREDIT: "Kredit",
        },
        blockedHeading: "Posting diblokir (aturan valuasi / periode / kustodi)",
        successPrefix: "Penerimaan bernilai diposting permanen:",
        replaySuffix: "(Pengulangan aman tanpa duplikasi stok atau jurnal.)",
        openInventoryLink: "Lihat di persediaan & valuasi",
        linkedSectionTitle: "Riwayat penerimaan bernilai pada GRN ini",
        emptyLinked: "Belum ada penerimaan bernilai pada dokumen kedatangan ini.",
        colAcceptanceRef: "Nomor penerimaan & tanggal",
        colLinkedRefs: "Referensi mutasi, akrual & jurnal",
        colAcceptedTotal: "Kuantitas & nilai (IDR)",
        gate1GlBadgePrefix: "Jurnal dermaga:",
        glBadgePrefix: "Jurnal penerimaan bernilai:",
        locationLabel: "Lokasi penyimpanan tujuan (opsional)",
        locationAutoOption: "Lokasi bawaan sesuai status stok",
        lotNumberLabel: "Nomor lot / batch",
        lotNumberPlaceholder: "Contoh: LOT-JKT-2611-01",
        lotRequiredBadge: "Lot wajib",
        lotDisabledNote: "Tanpa pelacakan lot",
        expiryDateLabel: "Tanggal kedaluwarsa (opsional)",
      },
      validation: {
        poRequired: "Pilih PO yang telah disetujui sebelum mencatat kedatangan.",
        deliveryNoteRequired: "Masukkan nomor Surat Jalan pemasok.",
        receivedDateRequired: "Pilih tanggal kedatangan barang.",
        stationRequired: "Masukkan dermaga atau stasiun penerimaan.",
        arrivalLinesRequired: "Masukkan kuantitas tiba lebih besar dari nol pada minimal satu baris PO.",
        invalidQtyFormat: "Kuantitas harus berupa angka desimal valid (maksimal 6 angka di belakang koma).",
        conservationMismatch:
          "Jumlah Menunggu + Ditahan + Dirilis + Ditolak harus sama persis dengan kuantitas fisik tiba.",
        discrepancyReasonRequired:
          "Pilih kode alasan selisih atau tuliskan catatan bila terdapat penahanan atau penolakan.",
        acceptanceLinesRequired:
          "Masukkan kuantitas terima lebih besar dari nol (maksimal sesuai sisa rilis dermaga).",
      },
      errors: {
        idempotency_key_required: "Kunci pengiriman belum tersedia; muat ulang formulir dan coba lagi.",
        gr_lines_required: "Pilih minimal satu baris barang PO dengan kuantitas lebih besar dari nol.",
        duplicate_po_line_in_arrival: "Setiap baris PO hanya boleh muncul satu kali per kedatangan GRN.",
        invalid_discrepancy_reason: "Kode alasan selisih tidak valid untuk pemeriksaan dermaga.",
        duplicate_receipt_idempotency_conflict:
          "Kunci yang sama sudah pernah dipakai dengan isi kedatangan berbeda.",
        duplicate_dock_check_idempotency_conflict:
          "Kunci pemeriksaan sudah pernah dipakai dengan angka disposisi berbeda.",
        foreign_or_missing_purchase_order: "PO tidak ditemukan pada perusahaan hukum ini.",
        po_not_eligible_for_receiving: "PO tidak memenuhi syarat penerimaan (harus berstatus disetujui dan terbuka).",
        duplicate_supplier_delivery_note:
          "Nomor Surat Jalan tersebut sudah terdaftar untuk pemasok yang sama di entitas ini.",
        po_line_not_in_current_approved_revision:
          "Salah satu baris PO tidak ada pada revisi PO yang sedang disetujui.",
        unsupported_uom_conversion: "Satuan pengiriman tidak memiliki konversi satuan aktif pada item ini.",
        fractional_discrete_base_quantity:
          "Item satuan diskrit tidak mengizinkan kuantitas dasar pecahan.",
        od01_overdelivery_release_blocked:
          "Pelepasan melebihi sisa komitmen PO yang disetujui diblokir. Tahan kelebihan di dermaga atau lakukan amandemen PO terlebih dahulu.",
        dock_quantity_conservation_mismatch:
          "Jumlah tidak seimbang: menunggu + ditahan + dilepas + ditolak harus sama dengan jumlah yang tiba.",
        dock_release_below_valued_accepted:
          "Kuantitas rilis tidak boleh lebih kecil dari jumlah yang sudah diterima bernilai.",
        acceptance_lines_required:
          "Masukkan kuantitas penerimaan bernilai minimal pada satu baris rilis.",
        invalid_stock_status: "Status stok tujuan tidak valid.",
        receipt_fully_rejected_unvalued:
          "Penerimaan yang seluruhnya ditolak tanpa nilai tidak memiliki sisa rilis untuk diterima bernilai.",
        non_stocked_item_not_inventory_eligible:
          "Barang non-stok atau jasa tidak masuk buku besar persediaan.",
        acceptance_qty_must_be_positive: "Kuantitas penerimaan bernilai harus lebih besar dari nol.",
        acceptance_exceeds_released_quantity:
          "Kuantitas melebihi saldo yang sudah dirilis dari dermaga; barang ditahan atau ditolak tidak boleh masuk persediaan bernilai.",
        od04_zero_or_negative_acceptance_value_blocked:
          "Penerimaan bernilai nol atau negatif diblokir oleh aturan valuasi persediaan.",
        od04_anomalous_valuation_pool_blocked:
          "Pool valuasi barang sedang diblokir oleh pemeriksaan keamanan valuasi dan memerlukan peninjauan sebelum dapat dilanjutkan.",
        duplicate_acceptance_idempotency_conflict:
          "Permintaan penerimaan dengan kunci yang sama sudah pernah dikirim dengan isi yang berbeda.",
        missing_inventory_asset_mapping:
          "Pemetaan akun GL Persediaan (1300) belum dikonfigurasi pada modul Keuangan.",
        missing_grni_clearing_mapping:
          "Akun kliring barang diterima belum ditagih (2110) belum dipetakan di pengaturan Keuangan.",
        period_closed:
          "Periode fiskal pada tanggal posting sudah ditutup (CLOSED) dan menolak posting akrual.",
        period_not_found_for_date:
          "Periode fiskal belum dibuat untuk tanggal posting yang dipilih.",
        insufficient_entity_permission:
          "Akun Anda tidak memiliki izin melakukan aksi ini pada entitas hukum ini.",
        concurrency_conflict: "Rekaman baru saja diubah transaksi lain secara bersamaan; muat ulang sebelum mencoba lagi.",
        lot_required_by_item_policy:
          "Barang ini mewajibkan nomor lot pada penerimaan bernilai.",
        lot_not_enabled_for_item: "Barang ini dikonfigurasi tanpa pelacakan lot.",
        location_zone_mismatch:
          "Zona lokasi tujuan tidak sesuai dengan status stok yang dipilih.",
        location_not_found: "Lokasi gudang tidak ditemukan pada perusahaan ini.",
        location_inactive: "Lokasi gudang yang dipilih sedang nonaktif.",
      },
    },
    inventory: {
      pageTitle: "Persediaan",
      backToOverview: "Ringkasan perusahaan",
      loadErrorTitle: "Gagal memuat buku besar persediaan perusahaan",
      retryButton: "Muat ulang data persediaan",
      od04PolicyBanner:
        "Stok dinilai dengan harga rata-rata bergerak. Barang dalam inspeksi atau diblokir tetap bernilai tetapi tidak dapat dijual.",
      od10PolicyBanner:
        "Stok tidak boleh negatif atau direservasi dua kali. Memindahkan stok dalam gudang tidak mengubah nilainya.",
      tabListLabel: "Tampilan modul persediaan",
      tabs: {
        positions: "Stok",
        inspections: "Inspeksi mutu",
        accruals: "Diterima, belum ditagih",
        movements: "Mutasi stok",
      },
      stats: {
        stockedItemsWithBalance: "Barang berstok",
        carryingValueTotal: "Nilai stok",
        openGrniTotal: "Diterima, belum ditagih",
        restrictedItemCount: "Barang dengan stok dibatasi",
      },
      filterSearchLabel: "Cari barang, penerimaan, atau pesanan",
      filterSearchPlaceholder: "Cari barang, penerimaan, atau pesanan...",
      filterStatusLabel: "Saring status stok",
      allStockStatuses: "Semua stok",
      refreshButton: "Segarkan",
      positionsCardTitle: "Stok per barang",
      emptyPositionsTitle: "Belum ada saldo persediaan bernilai",
      emptyPositionsBody:
        "Rekam dan konfirmasi penerimaan stok bernilai pada modul Penerimaan untuk mengisi posisi stok dan pool valuasi entitas ini.",
      colItem: "Barang",
      colBuckets: "Tersedia",
      colValuedQty: "Kuantitas",
      colMovingAverageCost: "Harga rata-rata dan nilai",
      colPoolStatus: "Status",
      colAction: "Aksi",
      inspectLedgerButton: "Riwayat stok",
      activeLedgerButton: "Riwayat stok",
      bucketCodes: {
        unrestricted: "Di gudang",
        qi: "Inspeksi",
        blocked: "Diblokir",
        available: "Tersedia",
      },
      poolStatusLabels: {
        ACTIVE: "Aktif",
        BLOCKED: "Diblokir aturan valuasi",
      },
      stockStatusLabels: {
        UNRESTRICTED: "Bebas pakai",
        QUALITY_INSPECTION: "Inspeksi mutu",
        BLOCKED: "Diblokir",
      },
      accrualStatusLabels: {
        OPEN: "Terbuka (belum ditagih)",
        PARTIALLY_CLEARED: "Sebagian dikliring",
        CLEARED: "Lunas dikliring",
      },
      movementTypeLabels: {
        PURCHASE_RECEIPT_ACCEPTANCE: "Penerimaan stok pembelian",
        LOCATION_TRANSFER: "Pemindahan lokasi gudang",
        QUALITY_STATUS_CHANGE: "Perubahan status mutu / pembatasan",
        OPERATIONAL_ISSUE: "Pemakaian / pengeluaran stok operasional",
        PURCHASE_RETURN_OUTBOUND: "Pengeluaran retur ke pemasok",
      },
      entryTypeLabels: {
        RECEIPT_ACCEPTANCE: "Penerimaan bernilai",
        OPERATIONAL_ISSUE: "Pengeluaran stok operasional",
        INVOICE_PRICE_ADJUSTMENT: "Penyesuaian harga faktur",
      },
      accrualsCardTitle: "Akrual penerimaan (menunggu pencocokan faktur)",
      emptyAccrualsTitle: "Belum ada akrual penerimaan terbuka",
      emptyAccrualsBody:
        "Akrual untuk barang yang diterima tetapi belum ditagih terbentuk otomatis saat penerimaan bernilai diposting.",
      colAccrualRef: "Nomor akrual & tanggal",
      colSourceChain: "Rantai sumber (penerimaan / GRN / PO / buku besar)",
      colSupplier: "Pemasok",
      colOpenVsAccrued: "Sisa terbuka & nilai akrual",
      colAccrualStatus: "Status akrual",
      movementsCardTitle: "Riwayat pergerakan stok",
      emptyMovementsTitle: "Belum ada mutasi stok",
      emptyMovementsBody: "Belum terdapat transaksi mutasi persediaan pada perusahaan ini.",
      colMovementRef: "Nomor mutasi & tanggal",
      colMovementType: "Jenis & sumber dokumen",
      colMovementQtyVal: "Kuantitas & valuasi (IDR)",
      colMovementActor: "Operator pelaksana",
      ledgerCardTitle: "Buku besar valuasi rata-rata bergerak per item",
      loadingLedger: "Memuat buku besar valuasi...",
      selectItemPrompt: "Pilih baris barang pada tabel posisi stok di atas untuk menelusuri riwayat HPP dan tautan jurnal buku besar.",
      emptyLedgerEntries: "Belum terdapat entri buku besar valuasi untuk barang ini.",
      colLedgerSeq: "Urutan",
      colLedgerSource: "Tanggal, sumber & jurnal buku besar",
      colLedgerDelta: "Delta qty · biaya satuan · nilai",
      colLedgerBeforeAfterCost: "HPP sebelum → sesudah",
      colLedgerCarrying: "Qty akhir & nilai buku",
      openReceivingLink: "Ke penerimaan",
      zoneTypeLabels: {
        RECEIVING_STAGING: "Area penerimaan",
        STORAGE: "Rak penyimpanan",
        QUARANTINE: "Zona karantina mutu",
        BLOCKED_HOLD: "Area barang diblokir",
        DISPATCH: "Area pengiriman",
      },
      lotPolicyLabels: {
        NONE: "Tanpa lot",
        OPTIONAL: "Lot opsional",
        REQUIRED: "Lot wajib",
      },
      inspectionStatusLabels: {
        PENDING: "Menunggu inspeksi",
        PARTIALLY_DECIDED: "Sebagian diputuskan",
        COMPLETED: "Selesai",
      },
      reservationStatusLabels: {
        ACTIVE: "Aktif",
        PARTIALLY_CONSUMED: "Sebagian terpakai",
        FULFILLED: "Terpenuhi",
        RELEASED: "Dilepaskan",
      },
      reservationSourceLabels: {
        SALES_ORDER: "Pesanan penjualan",
        MANUAL_HOLD: "Penahanan manual",
        FULFILLMENT: "Pemenuhan gudang",
      },
      qualityReasonLabels: {
        PASSED_SPECIFICATION: "Lulus uji spesifikasi",
        DAMAGED_OR_CONTAMINATED: "Kemasan rusak / terkontaminasi",
        SPEC_DEVIATION_HOLD: "Tahan deviasi spesifikasi",
        MISSING_CERTIFICATE: "Dokumen sertifikat / COA kurang",
        SUPERVISOR_REEVALUATION: "Evaluasi ulang pengawas",
      },
      inspectionsTab: {
        cardTitle: "Antrean inspeksi mutu penerimaan (karantina)",
        emptyTitle: "Tidak ada antrean inspeksi mutu",
        emptyBody: "Penerimaan bernilai dengan status Inspeksi Mutu akan otomatis muncul di sini untuk disposisi rilis atau blokir.",
        colInspectionRef: "Nomor inspeksi & sumber",
        colSourceLot: "Barang, lokasi karantina & lot",
        colQuantities: "Ringkasan kuantitas (pending / rilis / blokir)",
        colStatusAction: "Status & tindak lanjut",
        openItemButton: "Buka rincian stok & disposisi",
        releasedPrefix: "Dirilis",
        blockedPrefix: "Diblokir",
        pendingPrefix: "Menunggu",
      },
      detailSheet: {
        sectionTitle: "Lokasi stok",
        loadingDetail: "Memuat rincian lokasi, lot, inspeksi, dan reservasi...",
        selectPrompt: "Pilih baris barang pada tabel posisi stok di atas untuk mengelola lokasi, lot, disposisi mutu, dan reservasi.",
        reconciledBadge: "Terekonsiliasi",
        unreconciledBadge: "Perlu pemeriksaan rekonsiliasi",
        lotPolicyPrefix: "Kebijakan lot",
        metricTotalValued: "Di gudang",
        metricUnrestricted: "Bebas pakai",
        metricQualityInspection: "Dalam inspeksi",
        metricBlocked: "Diblokir",
        metricReserved: "Direservasi",
        metricAvailable: "Siap dijual",
        subTabOperations: "Lokasi, lot & operasi",
        subTabTimeline: "Status & linimasa mutasi",
        balancesTitle: "Saldo per lokasi gudang, lot & status",
        emptyBalances: "Belum ada rincian saldo lokasi pada barang ini.",
        colLocationZone: "Gudang & lokasi (zona)",
        colLotExpiry: "Nomor lot & kedaluwarsa",
        colStockStatus: "Status stok",
        colOnHandReservedAvailable: "Di tangan · direservasi · tersedia",
        operationsTitle: "Panel operasi persediaan & mutu",
        qualityReadOnlyNotice:
          "Mode baca mutu: Anda dapat mengelola operasional gudang namun tidak memiliki hak inspeksi mutu, sehingga keputusan rilis atau blokir dikunci.",
        warehouseManageReadOnlyNotice:
          "Mode baca saja: Anda tidak memiliki hak mengelola persediaan pada entitas ini untuk memindahkan stok, membuat reservasi, atau menambah lokasi.",
        dispositionCardTitle: "Keputusan disposisi inspeksi mutu",
        inspectionSelectLabel: "Dokumen inspeksi antrean",
        releaseQtyLabel: "Qty rilis ke bebas pakai",
        releaseLocationLabel: "Lokasi rak rilis",
        blockQtyLabel: "Qty diblokir",
        blockLocationLabel: "Lokasi blokir",
        reasonCodeLabel: "Kode alasan mutu",
        evidenceRefLabel: "Ref sertifikat / COA (opsional)",
        notesLabel: "Catatan keputusan / mutasi (opsional)",
        submitDispositionBusy: "Menyimpan Disposisi...",
        submitDispositionButton: "Catat disposisi mutu",
        dispositionSuccessPrefix: "Disposisi mutu tercatat permanen melalui mutasi",
        invalidDispositionQtyError: "Masukkan kuantitas rilis dan/atau blokir bernilai positif (total > 0).",
        invalidPositiveQtyError: "Masukkan kuantitas bernilai positif (> 0).",
        noPendingInspections: "Tidak ada inspeksi karantina yang menunggu keputusan pada item ini.",
        transferCardTitle: "Pemindahan lokasi dalam gudang (tanpa mengubah nilai buku)",
        sourceBalanceLabel: "Saldo & lokasi asal",
        emptyMovableBalancesOption: "Tidak ada saldo lokasi ber-stok",
        targetLocationLabel: "Lokasi tujuan (gudang sama)",
        emptyTransferTargetOption: "Tidak ada lokasi tujuan berzona kompatibel",
        transferQtyLabel: "Kuantitas pindah",
        postingDateLabel: "Tanggal mutasi",
        submitTransferBusy: "Memindahkan Stok...",
        submitTransferButton: "Pindahkan lokasi",
        transferSuccessPrefix: "Stok dipindahkan melalui mutasi",
        statusTransitionCardTitle: "Penahanan / pembukaan blokir status manual (mutu)",
        fromStatusLabel: "Dari status",
        toStatusLabel: "Ke status",
        fromLocationLabel: "Lokasi asal",
        toLocationLabel: "Lokasi tujuan",
        statusQtyLabel: "Kuantitas ubah status",
        submitStatusBusy: "Memproses Perubahan Status...",
        submitStatusButton: "Terapkan perubahan status",
        statusSuccessPrefix: "Status stok diperbarui melalui mutasi",
        reservationCardTitle: "Buat reservasi stok eksplisit",
        resLocationLabel: "Lokasi bebas pakai",
        emptyReserveBalanceOption: "Tidak ada saldo bebas pakai tersedia untuk direservasi",
        resLotLabel: "Lot (bila ada)",
        resSourceTypeLabel: "Jenis sumber",
        resSourceDocLabel: "Nomor dokumen sumber",
        resQtyLabel: "Kuantitas direservasi",
        resNotesLabel: "Catatan reservasi (opsional)",
        submitReserveBusy: "Membuat Reservasi...",
        submitReserveButton: "Kunci reservasi stok",
        reserveSuccessPrefix: "Reservasi dibuat:",
        reservationsTableTitle: "Daftar reservasi aktif & riwayat pelepasan",
        emptyReservations: "Belum ada reservasi tercatat untuk item ini.",
        releaseQtyPlaceholder: "Kosongkan = semua",
        releaseButton: "Lepas sebagian / nilai",
        releaseAllButton: "Lepas semua",
        releaseBusy: "Melepas...",
        colResRef: "Nomor reservasi & tanggal",
        colResSource: "Sumber & lokasi / lot",
        colResQty: "Reservasi · lepas · sisa",
        colResStatus: "Status & aksi",
        warehouseToggleLabel: "Gudang & lokasi",
        warehouseCodeLabel: "Kode gudang",
        warehouseNameLabel: "Nama gudang",
        createWarehouseButton: "Tambah gudang",
        warehouseSelectLabel: "Gudang induk",
        locationCodeLabel: "Kode lokasi",
        locationNameLabel: "Nama lokasi",
        zoneTypeLabel: "Zona lokasi",
        defaultReceivingLabel: "Lokasi default penerimaan",
        createLocationButton: "Simpan lokasi baru",
        createBusy: "Menyimpan...",
        warehouseCreatedMsg: "Gudang baru berhasil dibuat:",
        locationCreatedMsg: "Lokasi gudang baru berhasil dibuat:",
        timelineTitle: "Linimasa mutasi status, lokasi & valuasi",
        emptyTimeline: "Belum ada riwayat mutasi stok untuk item ini.",
        colTimelineRef: "Nomor mutasi & tanggal",
        colTimelineLocationLot: "Lokasi, zona & lot",
        colTimelineDelta: "Status & delta kuantitas",
        colTimelineCost: "HPP satuan · nilai buku delta",
        issueCardTitle: "Pengeluaran stok operasional",
        issueHint:
          "Keluarkan stok berstatus Bebas Pakai dan tidak tereservasi pada HPP rata-rata bergerak saat ini.",
        issueSourceLabel: "Referensi pemakaian",
        issueLocationLabel: "Saldo lokasi & lot",
        issueQtyLabel: "Kuantitas keluar",
        issueNotesLabel: "Catatan pemakaian",
        issueSubmitButton: "Posting pengeluaran stok",
        issueSubmitBusy: "Memposting pengeluaran...",
        issueSuccessPrefix: "Pengeluaran stok tercatat:",
        issueLotSelectLabel: "Lot",
        noLotOption: "Tanpa lot",
        emptyIssueBalanceOption: "Tidak ada saldo Bebas Pakai tersedia untuk dikeluarkan.",
      },
      errors: {
        od10_insufficient_available_stock:
          "Transaksi ditolak: saldo bebas pakai tidak mencukupi (terpotong reservasi aktif atau stok dibatasi).",
        od10_negative_stock_forbidden:
          "Saldo stok negatif pada lokasi maupun posisi entitas tidak diizinkan.",
        od10_restricted_stock_not_reservable:
          "Hanya stok berstatus Bebas Pakai yang dapat direservasi untuk pemenuhan.",
        pending_receipt_inspection_location_locked:
          "Stok karantina masih terkunci pada antrean inspeksi mutu; gunakan panel Disposisi Mutu untuk merilis atau memblokir.",
        location_zone_mismatch:
          "Zona lokasi tujuan tidak kompatibel dengan status stok yang dipilih.",
        disposition_exceeds_pending_quantity:
          "Jumlah rilis ditambah blokir melebihi sisa kuantitas karantina yang menunggu keputusan.",
        duplicate_warehouse_code: "Kode gudang sudah terdaftar pada perusahaan hukum ini.",
        duplicate_location_code: "Kode lokasi sudah terdaftar pada perusahaan hukum ini.",
        duplicate_disposition_idempotency_conflict:
          "Permintaan disposisi mutu ini sudah pernah dikirim dengan isi berbeda.",
        duplicate_reservation_idempotency_conflict:
          "Permintaan reservasi ini sudah pernah dikirim dengan isi berbeda.",
        duplicate_movement_idempotency_conflict:
          "Permintaan mutasi stok ini sudah pernah dikirim dengan isi berbeda.",
        insufficient_entity_permission:
          "Peran aktif Anda tidak memiliki izin untuk menjalankan tindakan tersebut pada entitas ini.",
        period_closed:
          "Periode fiskal pada tanggal posting berstatus ditutup.",
      },
    },
    payables: {
      pageTitle: "Hutang usaha, pencocokan faktur & selisih harga",
      backToOverview: "Ringkasan perusahaan",
      loadErrorTitle: "Gagal memuat modul hutang usaha perusahaan",
      retryButton: "Muat ulang data AP",
      accessDeniedTitle: "Akses modul hutang usaha ditolak",
      accessDeniedBody:
        "Hak akses entitas Anda tidak mencakup pembacaan atau pengelolaan faktur pemasok.",
      readOnlyBanner:
        "Mode baca saja: Anda memiliki izin baca AP tanpa izin ubah, persetujuan selisih harga, atau posting jurnal.",
      od03GovernanceTitle: "Kebijakan pencocokan tiga arah & jenis tagihan aktif",
      od03GovernanceBody:
        "Toleransi otomatis untuk selisih harga, kuantitas, dan saldo adalah nol (pencocokan tepat). Kelebihan tagih kuantitas dan selisih saldo memblokir posting; selisih harga memerlukan persetujuan independen dan diaporsionasi ke sisa cakupan stok (1300 Persediaan) dan selisih harga pembelian (5200).",
      od08GovernanceBody:
        "Hanya tagihan pemasok berbasis PO yang diaktifkan. Pengeluaran Non-PO dan Uang Muka Pemasok ditolak sampai kebijakannya disetujui.",
      od07TaxDisclaimer:
        "Kode pajak PPN Masukan & PPh 23 berstatus dapat dikonfigurasi; pastikan Faktur Pajak & NPWP lawan transaksi terverifikasi sebelum pelaporan.",
      tabListLabel: "Tampilan modul hutang usaha",
      tabs: {
        bills: "Faktur pemasok",
        grniQueue: "Antrean akrual terbuka",
        subledger: "Buku besar pembantu AP & jurnal",
        policyTax: "Kebijakan match & pajak",
      },
      stats: {
        openPayableLiability: "Saldo hutang usaha terbuka",
        openGrniPool: "Akrual menunggu tagihan",
        pendingApprovalBills: "Menunggu persetujuan 4-Mata",
        blockedPayables: "Hutang ditahan pembayaran",
      },
      refreshButton: "Segarkan",
      newBillButton: "Buat faktur pemasok baru",
      filterSearchLabel: "Cari nomor faktur, PO, atau pemasok",
      filterSearchPlaceholder: "Cari BILL / INV / PO / Pemasok...",
      billsCardTitle: "Daftar faktur pemasok & status pencocokan 3-Arah",
      emptyBillsTitle: "Belum ada faktur pemasok",
      emptyBillsBody:
        "Buat draf tagihan pemasok dari tab Antrean akrual terbuka untuk mencocokkan pesanan pembelian, penerimaan bernilai, dan faktur vendor.",
      grniQueueCardTitle: "Baris akrual terbuka siap ditagih",
      emptyGrniTitle: "Semua penerimaan telah ditagih",
      emptyGrniBody:
        "Belum ada baris akrual diterima belum ditagih dengan sisa terbuka untuk perusahaan ini.",
      subledgerCardTitle: "Buku besar pembantu hutang usaha & revaluasi harga",
      emptyPayablesTitle: "Belum ada saldo AP terbuka",
      emptyPayablesBody: "Item Hutang Usaha muncul otomatis ketika faktur pemasok yang telah disetujui diposting.",
      priceAdjustmentsTitle: "Riwayat penyesuaian valuasi & selisih harga",
      emptyPriceAdjustments: "Belum ada pencatatan selisih harga faktur pada perusahaan ini.",
      policySectionTitle: "Kebijakan pencocokan tiga arah aktif",
      exactMatchPolicyLabel: "Pencocokan tiga arah tanpa toleransi",
      taxTableTitle: "Kode pajak aktif untuk tagihan pemasok",
      createBillAction: "Tagih baris ini",
      composer: {
        titleNew: "Buat & pratinjau faktur pemasok (match 3-Arah)",
        titleEditPrefix: "Ubah draf faktur",
        cancelButton: "Tutup formulir",
        poSelectLabel: "Pesanan pembelian & pemasok",
        emptyPoOption: "Pilih PO dengan akrual terbuka...",
        accrualLineSelectLabel: "Baris akrual penerimaan",
        emptyAccrualOption: "Pilih baris akrual...",
        billTypeLabel: "Jenis tagihan",
        vendorInvoiceLabel: "Nomor faktur vendor",
        taxInvoiceLabel: "Nomor seri faktur pajak (opsional)",
        withholdingSlipLabel: "Ref. bukti potong PPh (opsional)",
        invoiceDateLabel: "Tanggal faktur",
        dueDateLabel: "Tanggal jatuh tempo",
        postingDateLabel: "Tanggal pratinjau pembukuan",
        declaredGrossLabel: "Total bruto faktur vendor (IDR)",
        syncComputedGrossButton: "Samakan dengan hitungan",
        billedQtyLabel: "Qty ditagih (base)",
        invoiceUnitPriceLabel: "Harga satuan faktur (IDR)",
        ppnCodeLabel: "Pajak masukan (PPN)",
        pphCodeLabel: "Pemotongan (PPh 23)",
        noneOption: "Tanpa pemotongan PPh",
        selectOptionPlaceholder: "Pilih kode pajak...",
        notesLabel: "Catatan faktur",
        previewButton: "Pratinjau match 3-Arah & dampak buku besar",
        previewBusy: "Menghitung...",
        saveDraftButton: "Simpan draf faktur",
        updateDraftButton: "Simpan perubahan draf",
        saveBusy: "Menyimpan...",
        previewTitle: "Hasil pratinjau pencocokan tiga arah & aporsionasi cakupan stok",
        comparisonTitle: "Perbandingan baris: PO · akrual terbuka · faktur",
        colOrderedAcceptedOpen: "PO · sisa belum ditagih · stok",
        colBilledPrice: "Qty & harga faktur",
        colVarianceSplit: "Selisih & split 1300/5200",
        colTaxes: "Pajak PPN / PPh",
        journalPreviewTitle: "Pratinjau jurnal buku besar",
        colJournalSide: "Posisi",
        colJournalAccount: "Akun buku besar",
        colJournalAmount: "Nominal (IDR)",
        sideDebit: "Debit",
        sideCredit: "Kredit",
        coveredStockLabel: "Porsi stok ada (ke persediaan 1300)",
        uncoveredPpvLabel: "Porsi sudah terpakai (ke PPV 5200)",
        projectedCostLabel: "Proyeksi HPP baru",
        bdDiffLabel: "Selisih bruto (BD)",
        netApLabel: "Net AP dibayar (2100)",
        stalePreviewNotice: "Nilai masukan berubah. Klik Pratinjau ulang sebelum menyimpan atau memposting.",
      },
      detail: {
        sectionTitle: "Detail faktur pemasok, jejak audit & kontrol AP",
        closeButton: "Tutup detail",
        headerRef: "Nomor & jenis",
        headerVendor: "Pemasok & jadwal",
        headerDates: "Faktur / jatuh tempo",
        headerMatchStatus: "Status match 3-Arah",
        headerPaymentBlock: "Status blokir pembayaran",
        headerTotals: "Ringkasan nilai (IDR)",
        colAction: "Aksi",
        openDetailButton: "Buka detail",
        activeDetailButton: "Detail terbuka",
        colLineVarianceOutcome: "Selisih & hasil pencocokan",
        editDraftButton: "Ubah draf faktur",
        blockingReasonsTitle: "Alasan pemblokiran pencocokan 3-Arah",
        linesTitle: "Rincian baris tagihan & hasil pencocokan",
        adjustmentsTitle: "Catatan aporsionasi cakupan stok & revaluasi",
        taxesTitle: "Determinasi pajak faktur",
        evaluationsTitle: "Riwayat evaluasi pencocokan (audit)",
        submitButton: "Ajukan persetujuan 4-Mata",
        submitBusy: "Mengajukan...",
        approveButton: "Setujui faktur",
        rejectButton: "Tolak ke draf",
        decideBusy: "Memproses keputusan...",
        approveVarianceCheckbox: "Konfirmasi persetujuan selisih harga satuan terhadap biaya penerimaan",
        applyBlockCheckbox: "Tahan pembayaran saat dibukukan",
        decisionReasonLabel: "Alasan keputusan persetujuan",
        decisionReasonPlaceholder: "Mis. selisih harga disetujui sesuai adendum supplier",
        blockReasonLabel: "Alasan penahanan pembayaran",
        sodSelfApprovalNotice:
          "Pemisahan tugas: pengaju faktur tidak boleh menyetujui atau menolak faktur yang diajukannya sendiri.",
        postSectionTitle: "Bukukan ke hutang usaha, persediaan & buku besar",
        postingDateLabel: "Tanggal pembukuan",
        postButton: "Tinjau posting faktur",
        postConfirmButton: "Posting permanen",
        postCancelButton: "Batal",
        postWarning: "Posting mencatat faktur di utang usaha dan buku besar serta dapat menyesuaikan nilai persediaan. Setelah diposting, faktur tidak dapat diedit.",
        postBusy: "Memposting...",
        blockControlTitle: "Kontrol blokir / rilis pembayaran hutang usaha",
        holdPaymentButton: "Tahan pembayaran",
        releasePaymentButton: "Rilis blokir pembayaran",
        blockBusy: "Memperbarui...",
        blockActionReasonLabel: "Alasan blokir / rilis",
        noPermSubmitHint: "Membutuhkan hak mengelola faktur pemasok untuk mengajukan faktur.",
        noPermApproveHint: "Membutuhkan wewenang persetujuan independen untuk memutuskan persetujuan.",
        noPermPostHint: "Membutuhkan hak posting faktur untuk memposting faktur ke utang usaha dan buku besar.",
        defaultApproveReason: "Disetujui setelah verifikasi pencocokan 3-arah",
        defaultRejectReason: "Dikembalikan ke draf untuk perbaikan",
        defaultManualHoldReason: "Ditahan manual saat persetujuan",
        defaultBlockHoldReason: "Pembayaran ditahan menunggu verifikasi dokumen",
        defaultReleaseReason: "Verifikasi selesai; blokir pembayaran dirilis",
      },
      micro: {
        unbilledGrniShort: "Sisa belum ditagih",
        poolOnHandShort: "Stok pool",
        onHandBeforeBillShort: "Stok sebelum tagihan",
        coveredShort: "Tertutup",
        uncoveredShort: "Tak tertutup",
        inv1300Short: "1300 Persediaan",
        ppv5200Short: "5200 PPV",
        openShort: "Terbuka",
        dueShort: "Jt tempo",
        invShort: "Faktur",
        whtShort: "PPh",
        varShort: "Selisih",
        netShort: "Netto",
        macShort: "HPP Rata-Rata",
        ppToleranceShort: "Toleransi harga",
        dqToleranceShort: "Toleransi kuantitas",
        bdLimitShort: "Batas selisih saldo",
        priceShort: "Harga",
        qtyShort: "Kuantitas",
        balanceShort: "Saldo",
        effectiveShort: "Berlaku",
      },
      evaluationStageLabels: {
        DRAFT_PREVIEW: "Pratinjau draf",
        SUBMIT: "Pengajuan",
        POST_COMMIT: "Pembukuan",
      },
      billStatusLabels: {
        DRAFT: "Draf",
        PENDING_APPROVAL: "Menunggu persetujuan",
        APPROVED: "Disetujui (siap post)",
        POSTED: "Sudah diposting",
        CANCELLED: "Dibatalkan",
      },
      matchStatusLabels: {
        MATCHED: "Cocok tepat (exact match)",
        WITHIN_TOLERANCE: "Dalam toleransi",
        APPROVAL_REQUIRED: "Wajib persetujuan selisih",
        POSTING_BLOCKED: "Diblokir sebelum post",
      },
      dimensionOutcomeLabels: {
        MATCHED: "Cocok",
        WITHIN_TOLERANCE: "Dalam toleransi",
        VARIANCE_APPROVAL_REQUIRED: "Perlu persetujuan",
        BLOCKED: "Diblokir",
      },
      paymentBlockLabels: {
        NONE: "Siap dibayar",
        PAYMENT_BLOCKED: "Pembayaran ditahan",
        RELEASED: "Blokir dirilis",
      },
      payableStatusLabels: {
        OPEN: "Terbuka",
        PARTIALLY_PAID: "Dibayar sebagian",
        PAID: "Lunas",
        REVERSED: "Dibalik",
      },
      taxRoleLabels: {
        PPN_INPUT: "PPN masukan",
        PPH_WITHHOLDING: "Pemotongan PPh",
      },
      taxFamilyLabels: {
        PPN: "PPN",
        PPH: "PPh",
      },
      errors: {
        od03_unreviewed_tolerance_policy_blocked:
          "Perubahan toleransi otomatis untuk selisih harga, kuantitas, dan saldo diblokir sampai kebijakannya ditinjau.",
        od08_non_po_bill_not_supported:
          "Tagihan Non-PO maupun Uang Muka ditolak sampai kebijakannya disetujui.",
        self_approval_forbidden:
          "Pemisahan tugas melarang pengaju menyetujui pengajuannya sendiri.",
        variance_approval_acknowledgement_required:
          "Centang konfirmasi persetujuan selisih harga sebelum menyetujui/memposting faktur dengan PP variance.",
        bill_must_be_approved_before_post:
          "Faktur pemasok wajib disetujui secara independen sebelum dapat diposting ke AP & GL.",
        three_way_match_blocked:
          "Pencocokan tiga arah memblokir posting (periksa selisih kuantitas, selisih saldo, NPWP pajak, atau batas nilai buku persediaan).",
        overbilling_blocked:
          "Kuantitas yang ditagih melebihi sisa barang diterima yang belum ditagih.",
        posting_blocked:
          "Faktur diblokir dan tidak dapat dibukukan.",
        od04_valuation_floor_breached:
          "Penyesuaian harga negatif ditolak karena akan membuat nilai buku persediaan menjadi nol atau negatif.",
        od04_anomalous_valuation_pool_blocked:
          "Valuasi stok perlu ditinjau sebelum faktur ini dapat diposting.",
        counterparty_npwp_required_for_rate:
          "Aturan pajak ini memerlukan NPWP mitra usaha.",
        four_eyes_self_approval_forbidden:
          "Persetujuan independen diperlukan: Anda tidak dapat menyetujui atau memposting faktur yang Anda ajukan sendiri.",
        bill_lines_required:
          "Faktur wajib memiliki minimal satu baris penerimaan yang cocok.",
        duplicate_accrual_line_in_bill:
          "Baris penerimaan untuk item yang sama tidak boleh muncul lebih dari sekali pada satu faktur.",
        invalid_bill_line_values:
          "Baris faktur wajib memiliki kuantitas, harga satuan, dan nilai bersih positif.",
        dq_exceeds_unbilled_accepted_capacity:
          "Selisih kuantitas memblokir posting faktur.",
        bd_header_difference_blocked:
          "Selisih saldo header memblokir posting faktur.",
        ppn_tax_blocked:
          "Kode pajak PPN tidak valid atau belum siap digunakan.",
        pph_withholding_blocked:
          "Kode pajak pemotongan PPh tidak valid atau belum siap digunakan.",
        withholding_exceeds_gross_bill:
          "Nilai hutang bersih setelah pemotongan pajak harus tetap positif.",
        account_not_postable:
          "Akun tujuan harus aktif dan dapat diposting.",
        duplicate_supplier_invoice_number:
          "Nomor faktur vendor sudah terdaftar untuk pemasok yang sama pada entitas ini.",
        period_closed:
          "Periode akuntansi pada tanggal posting berstatus ditutup atau dikunci.",
        insufficient_entity_permission:
          "Izin entitas aktif Anda tidak mencukupi untuk menjalankan tindakan AP ini.",
      },
      matchReasonDetails: {
        duplicate_accrual_line_in_bill:
          "Baris penerimaan untuk item {item} tidak boleh muncul lebih dari sekali pada satu faktur.",
        invalid_bill_line_values:
          "Baris {line} ({item}) wajib memiliki kuantitas, harga satuan, dan nilai bersih positif.",
        dq_exceeds_unbilled_accepted_capacity:
          "Selisih kuantitas memblokir posting: baris {line} ({item}) menagih {billed} sedangkan sisa kapasitas diterima belum ditagih hanya {remaining}.",
        bd_header_difference_blocked:
          "Selisih saldo memblokir posting: total bruto yang dinyatakan ({declared}) berbeda dari subtotal ditambah PPN terhitung ({computed}) sebesar {difference}.",
        ppn_tax_blocked:
          "Kode pajak PPN pada baris {line} tidak valid atau belum siap digunakan.",
        pph_withholding_blocked:
          "Kode pajak pemotongan PPh pada baris {line} tidak valid atau belum siap digunakan.",
        account_not_postable:
          "Akun {account} ({purpose}) harus aktif dan dapat diposting.",
        period_closed:
          "Periode fiskal {period} berstatus {status} dan menolak posting baru.",
        od04_valuation_floor_breached:
          "Penyesuaian harga negatif sebesar {adjustment} akan menurunkan nilai buku ({carrying}) pada {quantity} unit menjadi nol atau negatif.",
        od04_anomalous_valuation_pool_blocked:
          "Valuasi stok perlu ditinjau: kuantitas {quantity}, nilai buku {value}.",
      },
    },
    returns: {
      pageTitle: "Retur pemasok, penggantian & kredit",
      lead: "Penanganan penolakan fisik di dermaga, retur bernilai sebelum tagihan, dan retur setelah faktur AP diposting dengan kontrol persetujuan independen serta kebijakan retur dan pajak.",
      backToOverview: "Kembali ke ringkasan",
      loadErrorTitle: "Gagal memuat modul retur pemasok",
      retryButton: "Coba lagi",
      refreshButton: "Segarkan",
      readOnlyBanner:
        "Mode baca saja: peran Anda pada entitas ini hanya dapat melihat data; penyusunan draf, persetujuan, eksekusi retur, dan penerimaan pengganti dinonaktifkan.",
      od05PolicyBanner:
        "Penolakan di dermaga dan penerimaan belum ditagih mendukung penggantian (RPA) tanpa faktur tambahan; retur setelah faktur AP diposting wajib menggunakan nota kredit pemasok dan diblokir untuk penggantian langsung atau faktur yang sudah dibayar.",
      od07PolicyBanner:
        "Retur faktur kena PPN wajib mencantumkan Nomor Nota Retur sebelum pengiriman atau eksekusi. Pembalikan PPN mengkredit 1410 PPN Masukan; faktur dengan pemotongan PPh diblokir sementara.",
      matrixToggleShow: "Lihat aturan retur",
      matrixToggleHide: "Sembunyikan aturan retur",
      matrixTitle: "Aturan retur pemasok",
      colMatrixCase: "Kasus retur",
      colMatrixResolution: "Resolusi",
      colMatrixPrecondition: "Prasyarat",
      colMatrixEffect: "Dampak stok, akrual & buku besar",
      colMatrixDisposition: "Keputusan",
      stats: {
        pendingApprovalCount: "Menunggu persetujuan",
        openReplacementCount: "Otorisasi pengganti terbuka (RPA)",
        unbilledGrniReversedTotal: "Akumulasi pembalikan akrual",
        supplierCreditNotesTotal: "Akumulasi nota kredit pemasok",
      },
      tabListLabel: "Tampilan buku besar retur pemasok",
      tabs: {
        queued: "Antrean sumber retur",
        returns: "Otorisasi retur (SRN)",
        replacements: "Penggantian barang (RPA)",
        credits: "Nota kredit pemasok (SCN)",
      },
      subQueues: {
        m1Unvalued: "Penolakan di dermaga tanpa nilai",
        m2Unbilled: "Penerimaan bernilai belum ditagih",
        m3Billed: "Faktur AP terposting",
      },
      prepareReturnButton: "Buat retur",
      receiveReplacementButton: "Terima pengganti",
      openDetailButton: "Buka detail",
      activeDetailButton: "Sedang dibuka",
      creditedShort: "Dikreditkan",
      replacementBadgeShort: "Pengganti",
      kpiUnits: {
        rpaShort: "RPA",
        unitShort: "unit",
      },
      micro: {
        qtyShort: "kuant",
        invShort: "Persediaan",
        creditShort: "Kredit",
        delivShort: "Tiba",
        accShort: "Terima",
        apDeltaShort: "Selisih AP",
        billShort: "Faktur",
        payableShort: "Hutang",
        baseShort: "DPP",
        grniShort: "akrual",
        poolShort: "Saldo",
        grniOpenShort: "Sisa akrual terbuka",
        dockCustodyLabel: "Kustodi dermaga",
      },
      matrixRulesByCode: {
        M1: {
          label: "Ditolak di dermaga",
          resolution: "Penggantian barang (RPA) / tutup tanpa pengganti",
          precondition: "Kuantitas ditolak pada pemeriksaan dermaga (belum diterima bernilai)",
          effect: "Tanpa jurnal persediaan atau akrual; opsional otorisasi pengganti (tagihan tambahan Rp 0)",
        },
        M2: {
          label: "Retur stok belum ditagih",
          resolution: "Tutup tanpa pengganti / penggantian barang (RPA)",
          precondition: "Akrual belum ditagih masih terbuka, stok tersedia, periode terbuka, disetujui penyetuju kedua",
          effect: "Stok berkurang dengan penyesuaian akrual dan selisih harga; otorisasi pengganti opsional",
        },
        M3: {
          label: "Nota kredit pemasok",
          resolution: "Nota kredit pemasok (SCN)",
          precondition: "Faktur terposting belum dibayar, PPh nol, wajib Nota Retur jika kena PPN, disetujui penyetuju kedua AP",
          effect: "Kredit 1300 Persediaan + Nota Kredit SCN + Debit 2100 AP + Kredit 1410 PPN +/- 5200 PPV",
        },
        M4: {
          label: "Penggantian setelah penagihan",
          resolution: "Penggantian barang (RPA)",
          precondition: "Barang berasal dari faktur AP yang sudah diposting",
          effect: "Diblokir otomatis oleh kebijakan retur; wajib menggunakan nota kredit pemasok",
        },
        M5: {
          label: "Tagihan lunas atau dibayar sebagian",
          resolution: "Nota kredit pemasok (SCN)",
          precondition: "Faktur AP terkait sudah dibayar sebagian atau penuh",
          effect: "Diblokir otomatis oleh kebijakan retur karena tagihan sudah dibayar; memerlukan mekanisme pengembalian kas terpisah",
        },
        M6: {
          label: "Tagihan dengan pemotongan PPh",
          resolution: "Nota kredit pemasok (SCN)",
          precondition: "Baris faktur AP mengandung pemotongan pajak PPh",
          effect: "Diblokir otomatis oleh aturan pajak hingga prosedur penyesuaian pemotongan PPh ditetapkan",
        },
        M7: {
          label: "Periode ditutup atau dikunci",
          resolution: "Semua mode (retur bernilai)",
          precondition: "Periode akuntansi pada tanggal posting berstatus Ditutup atau Terkunci",
          effect: "Posting hanya dapat dilakukan pada periode terbuka. Pilih tanggal posting dalam periode terbuka.",
        },
      },
      paidAmountShort: "Dibayar",
      emptyUnvaluedTitle: "Tidak ada penolakan dermaga terbuka",
      emptyUnvaluedBody: "Unit yang ditolak di dermaga (belum diklaim retur) akan muncul di sini.",
      emptyUnbilledTitle: "Tidak ada baris terbuka yang belum ditagih",
      emptyUnbilledBody: "Penerimaan bernilai dengan saldo belum ditagih dan stok tersedia muncul di sini.",
      emptyBilledTitle: "Tidak ada baris faktur terposting",
      emptyBilledBody: "Baris faktur AP berstatus terposting yang memenuhi syarat Nota Kredit akan muncul di sini.",
      emptyReturnsTitle: "Belum ada dokumen retur pemasok",
      emptyReturnsBody: "Pilih sumber dari Antrean Sumber Retur untuk menyusun retur pemasok.",
      emptyReplacementsTitle: "Belum ada otorisasi penggantian (RPA)",
      emptyReplacementsBody: "RPA diterbitkan otomatis saat retur dengan mode penggantian dieksekusi.",
      emptyCreditsTitle: "Belum ada nota kredit pemasok (SCN)",
      emptyCreditsBody: "Nota Kredit SCN-YYYY-NNNNN tercatat otomatis saat retur dengan Nota Kredit dieksekusi.",
      colSourceDoc: "Dokumen sumber",
      colItemAndPo: "Barang & PO",
      colQtyEligible: "Kuantitas & sisa layak",
      colUnitCostPrice: "Biaya / harga satuan",
      colMatrixState: "Kelayakan retur",
      colAction: "Tindakan",
      colReturnNumber: "Nomor retur & tanggal",
      colCaseAndMode: "Kasus & mode resolusi",
      colAmounts: "Dampak nilai (persediaan / akrual / kredit)",
      colStatus: "Status & pelaku",
      colRpaNumber: "Nomor RPA & retur",
      colRpaEntitlement: "Jatah kuantitas pengganti",
      colRpaCost: "Biaya satuan pengganti yang disetujui",
      colCreditNumber: "Nomor SCN & faktur",
      colNotaRetur: "Nota retur pajak",
      colCreditBreakdown: "Rincian kredit (DPP / PPN / total / PPV)",
      colPostedRefs: "Jurnal & mutasi stok",
      composer: {
        title: "Penyusun retur pemasok & pratinjau dampak langsung",
        closeButton: "Tutup penyusun",
        sourceSummaryLabel: "Sumber terpilih",
        caseTypeLabel: "Jenis kasus retur",
        resolutionModeLabel: "Mode resolusi",
        returnDateLabel: "Tanggal retur",
        reasonCodeLabel: "Alasan retur",
        carrierRefLabel: "Referensi ekspedisi / resi",
        carrierRefPlaceholder: "Mis. TRK-JKT-001",
        taxReturnNoteLabel: "Nomor nota retur pajak",
        taxReturnNotePlaceholder: "Mis. NR-2026-0001",
        taxReturnNoteHint: "Wajib diisi untuk retur faktur kena PPN.",
        notesLabel: "Catatan retur",
        notesPlaceholder: "Catatan inspeksi atau instruksi pengiriman",
        lineQtyLabel: "Kuantitas retur (satuan dasar)",
        stockLocationLabel: "Lokasi & status stok sumber",
        noLocationNeeded: "Penolakan fisik dermaga — tidak mengurangi saldo stok buku.",
        lineNotesLabel: "Catatan baris",
        previewButton: "Pratinjau dampak buku besar & kebijakan",
        previewBusy: "Menghitung Pratinjau...",
        saveDraftButton: "Simpan draf retur",
        saveDraftBusy: "Menyimpan Draf...",
        updateDraftButton: "Perbarui draf",
        previewTitle: "Hasil evaluasi matriks & pratinjau jurnal",
        previewBlockedLabel: "Diblokir kebijakan",
        previewSupportedLabel: "Memenuhi syarat",
        previewBlockedGlNotice:
          "Pratinjau entri jurnal ditekan karena skenario ini diblokir oleh kebijakan retur atau aturan pajak.",
        previewZeroGlNotice:
          "Tidak ada entri jurnal untuk ditampilkan pada kombinasi ini.",
        previewPeriodOpen: "Periode akuntansi terbuka",
        previewPeriodClosed: "Periode akuntansi ditutup",
        previewInventoryCredit: "Kredit persediaan (1300)",
        previewGrniReversal: "Pembalikan akrual",
        previewCreditSubtotal: "Subtotal kredit (DPP)",
        previewPpnReversal: "Balik PPN masukan (1410)",
        previewCreditTotal: "Total nota kredit",
        previewPpvDifference: "Selisih biaya MAC / PPV (5200)",
        journalPreviewTitle: "Pratinjau entri jurnal seimbang",
        colDebit: "Debit",
        colCredit: "Kredit",
      },
      replacementModal: {
        title: "Terima pengiriman pengganti terkait RPA",
        subtitle: "Catat kedatangan barang pengganti sesuai sisa kuota RPA. Saat stok diterima, gunakan biaya satuan yang telah disetujui.",
        remainingEntitlementLabel: "Sisa hak pengganti terbuka",
        commercialPriceNote: "Harga komersial Tambahan: rp 0 (pengganti tanpa tagihan baru)",
        authorizedCostLabel: "Biaya satuan pengganti yang disetujui",
        receivedQtyLabel: "Kuantitas diterima (satuan dasar)",
        receivedDateLabel: "Tanggal kedatangan",
        deliveryNoteLabel: "Nomor surat jalan pengganti",
        deliveryNotePlaceholder: "Mis. SJ-RPA-2026-01",
        stationLabel: "Stasiun penerimaan dermaga",
        stationPlaceholder: "Dermaga A — pengganti",
        vehicleRefLabel: "Kendaraan / segel (opsional)",
        notesLabel: "Catatan kedatangan (opsional)",
        flagInspectionLabel: "Tandai untuk pemeriksaan mutu tambahan di dermaga",
        submitButton: "Catat kedatangan pengganti ke GRN",
        submitBusy: "Mencatat Kedatangan...",
        cancelButton: "Batal",
      },
      detail: {
        selectPromptTitle: "Pilih otorisasi retur pemasok",
        selectPromptBody:
          "Pilih baris SRN pada tab Otorisasi Retur atau simpan draf baru untuk melihat rantai asal, persetujuan independen, dan eksekusi buku besar.",
        closeSheet: "Tutup panel",
        headerReturnNumber: "Nomor retur & draf",
        headerSourceChain: "Rantai dokumen asal",
        headerSupplier: "Pemasok & nota retur",
        headerCaseResolution: "Kasus & mode resolusi",
        lineageTitle: "Jejak referensi terkait",
        linesTitle: "Rincian baris retur & alokasi sumber stok",
        colItem: "Barang",
        colQty: "Kuantitas retur",
        colInvGrni: "Kredit persediaan / akrual",
        colCreditPpnPpv: "Kredit AP / PPN / PPV",
        colSourceBucket: "Lokasi & status sumber",
        taxDeterminationsTitle: "Penentuan pembalikan pajak Indonesia",
        taxBaseLabel: "Dasar pembalikan",
        taxAmountLabel: "Pembalikan PPN (1410)",
        creditNoteSummaryTitle: "Nota kredit pemasok tercatat",
        replacementLinksTitle: "Otorisasi penggantian barang terbit (RPA)",
        livePreviewTitle: "Pratinjau dampak saat eksekusi",
        submitButton: "Ajukan persetujuan",
        submitBusy: "Mengajukan...",
        decisionTitle: "Keputusan persetujuan independen",
        decisionReasonLabel: "Catatan / alasan keputusan",
        approveButton: "Setujui retur",
        rejectButton: "Tolak / kembalikan ke draf",
        decisionBusy: "Memproses Keputusan...",
        sodHint: "Pemisahan tugas: pengaju retur tidak dapat menyetujui pengajuannya sendiri.",
        executeTitle: "Eksekusi retur ke stok, akrual, nota kredit & buku besar",
        postingDateLabel: "Tanggal eksekusi / pembukuan",
        executeButton: "Eksekusi retur sekarang",
        executeBusy: "Mengeksekusi...",
        noPermManageHint:
          "Memerlukan hak mengelola penerimaan, persediaan, atau faktur pemasok pada entitas ini untuk mengajukan draf.",
        noPermApproveHint:
          "Memerlukan wewenang persetujuan independen untuk memutuskan.",
        noPermExecuteHint:
          "Memerlukan hak eksekusi pada entitas ini untuk menerima stok, mengelola persediaan, atau memposting faktur.",
        defaultApproveReason: "Retur terverifikasi dan disetujui sesuai bukti",
        defaultRejectReason: "Dikembalikan ke draf untuk koreksi kuantitas atau dokumen",
      },
      caseTypeLabels: {
        UNVALUED_DOCK_REJECTION: "Ditolak di dermaga",
        VALUED_UNBILLED_RETURN: "Retur stok belum ditagih",
        VALUED_BILLED_RETURN: "Retur stok yang sudah ditagih",
        "VALUED_*": "Retur Bernilai",
      },
      resolutionModeLabels: {
        CLOSE_WITHOUT_REPLACEMENT: "Tutup tanpa pengganti",
        REPLACEMENT_ONLY: "Penggantian barang (RPA)",
        AP_CREDIT_NOTE: "Nota kredit pemasok (SCN)",
      },
      statusLabels: {
        DRAFT: "Draf",
        PENDING_APPROVAL: "Menunggu persetujuan",
        APPROVED: "Disetujui (siap eksekusi)",
        EXECUTED: "Dieksekusi",
        CANCELLED: "Dibatalkan",
      },
      dispositionLabels: {
        SUPPORTED: "Didukung",
        BLOCKED_POLICY_OD05: "Diblokir kebijakan retur",
        BLOCKED_POLICY_OD07: "Diblokir aturan pajak",
        BLOCKED_CLOSED_PERIOD: "Periode ditutup",
      },
      rpaStatusLabels: {
        ACTIVE: "Terbuka (menunggu pengganti)",
        PARTIALLY_RECEIVED: "Sebagian diterima",
        FULFILLED: "Terpenuhi penuh",
        CANCELLED: "Dibatalkan",
      },
      reasonCodeLabels: {
        DAMAGED_OR_DEFECTIVE: "Barang rusak atau cacat mutu",
        WRONG_ITEM_OR_SPEC: "Salah barang / tidak sesuai spesifikasi",
        OVERDELIVERY_RETURN: "Pengembalian kelebihan pengiriman",
        EXPIRED_OR_SHORT_SHELF_LIFE: "Kedaluwarsa atau umur simpan pendek",
        COMMERCIAL_AGREEMENT_RETURN: "Retur sesuai kesepakatan komersial",
      },
      errors: {
        od05_billed_replacement_policy_blocked:
          "Penggantian barang (RPA) ditolak untuk barang yang sudah memiliki faktur terposting. Gunakan Nota Kredit Pemasok (SCN).",
        od05_paid_bill_return_policy_blocked:
          "Retur otomatis diblokir pada tagihan lunas atau yang sudah dibayar sebagian.",
        od07_withholding_return_reversal_blocked:
          "Pembuatan Nota Kredit otomatis diblokir pada baris faktur yang memiliki pemotongan PPh.",
        od07_nota_retur_required:
          "Nomor Nota Retur pajak wajib diisi untuk membalik PPN Masukan pada retur faktur kena pajak.",
        self_approval_forbidden:
          "Pemisahan tugas melarang pengaju menyetujui pengajuan retur sendiri.",
        period_closed:
          "Periode akuntansi pada tanggal posting atau eksekusi berstatus ditutup.",
        replacement_entitlement_exceeded:
          "Kuantitas penerimaan pengganti melebihi sisa hak terbuka pada otorisasi RPA.",
        return_quantity_exceeds_eligible:
          "Kuantitas retur melebihi sisa kuantitas sumber yang memenuhi syarat atau stok tersedia.",
        od04_valuation_floor_breached:
          "Retur ditolak karena akan membuat nilai buku persediaan tersisa menjadi nol atau negatif.",
        insufficient_entity_permission:
          "Izin entitas aktif Anda tidak mencukupi untuk menjalankan tindakan retur ini.",
      },
    },
    payments: {
      pageTitle: "Pembayaran pemasok, kliring keluar & rekonsiliasi bank",
      lead: "Penyelesaian AP dua tahap: usulan & simulasi berkas instruksi (tanpa dampak buku besar/AP), rilis oleh penyetuju kedua ke kliring keluar, dan rekonsiliasi mutasi bank ke kas.",
      backToOverview: "Kembali ke ringkasan",
      openPayablesLink: "Buka buku besar AP",
      loadErrorTitle: "Gagal memuat data pembayaran dan perbankan",
      retryButton: "Muat ulang data",
      refreshButton: "Segarkan",
      readOnlyBanner: "Mode hanya-baca: akun Anda memiliki otoritas melihat pembayaran/bank, namun mutasi usulan, rilis, impor mutasi, dan rekonsiliasi memerlukan izin AP/Keuangan aktif.",
      od06PolicyBanner: "Berkas instruksi pembayaran bersifat simulasi: tidak mengirim dana ke bank dan tidak memposting buku besar atau hutang usaha. Pelepasan ke Kliring Keluar membutuhkan otorisasi independen dan referensi rilis eksplisit.",
      policyToggleShow: "Lihat tahapan kliring",
      policyToggleHide: "Sembunyikan tahapan",
      policyStagesTitle: "Kontrol penyelesaian dua tahap & kliring keluar (1120)",
      statsAriaLabel: "Ringkasan metrik penyelesaian dan kliring bank",
      preparedByPrefix: "Disiapkan:",
      releasedByPrefix: "Dirilis:",
      clearingOpenShort: "Kliring 1120:",
      settledShort: "Terekonsiliasi:",
      paidShort: "Dibayar:",
      openShort: "Belum Padan:",
      glCashPrefix: "Kas buku besar:",
      glClearingPrefix: "Kliring:",
      statusActiveLabel: "Aktif",
      statusInactiveLabel: "Nonaktif",
      stageCards: {
        stage1Title: "1. Draf & simulasi berkas",
        stage1Body: "Alokasi faktur AP terbuka; pratinjau CSV hanya simulasi (0 buku besar, AP tetap terbuka).",
        stage2Title: "2. Rilis dengan persetujuan independen",
        stage2Body: "Penyetuju independen + referensi rilis memposting jurnal hutang ke kliring keluar.",
        stage3Title: "3. Rekonsiliasi mutasi bank",
        stage3Body: "Padankan baris debit rekening koran satu kali.",
        stage4Title: "4. Penolakan & Pembalikan",
        stage4Body: "Pembayaran dirilis yang ditolak bank dibalik via jurnal kompensasi, membuka kembali AP.",
      },
      stats: {
        openPayablesTotal: "Saldo hutang terbuka layak",
        pendingReleaseTotal: "Usulan simulasi / siap rilis (0 buku besar)",
        outboundClearingOpen: "Saldo kliring keluar 1120 terbuka",
        reconciledBankTotal: "Mutasi kas 1110 terekonsiliasi",
      },
      proofReconciled: "Kliring 1120 cocok dengan buku pembantu",
      proofMismatch: "Selisih kliring 1120 terdeteksi",
      tabListLabel: "Tampilan penyelesaian pemasok dan bank",
      tabs: {
        payments: "Usulan & kliring pembayaran (PAY)",
        reconciliation: "Mutasi bank & rekonsiliasi (BST / BMK)",
        accounts: "Rekening bank & bukti kliring 1120",
      },
      composer: {
        toggleOpen: "Buat usulan pembayaran",
        toggleClose: "Tutup form usulan",
        title: "Komposer usulan pembayaran pemasok (0 buku besar saat draf)",
        bankAccountLabel: "Rekening sumber pembayaran",
        payableLabel: "Faktur hutang terbuka",
        allocatedAmountLabel: "Nominal dialokasikan (IDR)",
        beneficiaryBankLabel: "Bank tujuan pemasok",
        beneficiaryAccountLabel: "No. rekening pemasok",
        beneficiaryHolderLabel: "Nama pemilik rekening",
        paymentMethodLabel: "Metode pembayaran",
        paymentDateLabel: "Tanggal pembayaran",
        notesLabel: "Catatan / keterangan",
        previewTitle: "Konfirmasi ringkasan sebelum rilis",
        previewSimulationWarning: "Menyimpan draf hanya mengunci alokasi antrean — saldo AP dan buku besar baru berubah setelah rilis penyetuju kedua.",
        submitCreate: "Simpan usulan pembayaran",
        creating: "Menyimpan usulan...",
        noOpenPayables: "Tidak ada hutang terbuka yang bebas blokir pembayaran.",
        noActiveBankAccounts: "Belum ada rekening bank aktif terkonfigurasi.",
      },
      tables: {
        paymentsTitle: "Daftar pembayaran & kliring pemasok",
        emptyPayments: "Belum ada usulan atau pembayaran pemasok tercatat.",
        colPaymentRef: "Referensi & berkas simulasi",
        colSupplierBank: "Pemasok & rekening tujuan",
        colStageAmount: "Nominal & sisa kliring 1120",
        colClearingJournal: "Status & jurnal buku besar",
        colActions: "Tindakan",
        openDetailCta: "Detail & kontrol",
        openPayablesTitle: "Hutang usaha terbuka layak bayar",
        emptyOpenPayables: "Tidak ada saldo AP terbuka.",
        colPayable: "Nomor AP & pemasok",
        colInvoiceDue: "Faktur & jatuh tempo",
        colBalance: "Sisa terbuka / sudah dibayar",
        statementsTitle: "Rekening koran bank terimpor",
        emptyStatements: "Belum ada rekening koran bank diimpor.",
        colStatement: "Nomor & referensi mutasi",
        colBankTotals: "Rekening · total debit",
        statementLinesTitle: "Baris mutasi bank (staging rekonsiliasi)",
        emptyStatementLines: "Belum ada baris mutasi bank.",
        colLineRef: "Referensi & keterangan",
        colDirectionAmt: "Arah & sisa belum padan",
        colMatchStatus: "Status padan",
        colReconcileAction: "Padankan",
        matchesTitle: "Riwayat rekonsiliasi bank (BMK)",
        emptyMatches: "Belum ada padanan rekonsiliasi bank.",
        colMatchNo: "Nomor padan & tanggal",
        colMatchedDocs: "Pembayaran & ref mutasi",
        colMatchGl: "Jurnal kliring & nilai",
        colReverseAction: "Pembalikan",
        bankAccountsTitle: "Master rekening bank perusahaan",
        emptyBankAccounts: "Belum ada rekening bank.",
      },
      statementImport: {
        toggleOpen: "Impor mutasi CSV",
        toggleClose: "Tutup form impor",
        title: "Impor baris rekening koran CSV (cegah duplikasi sidik jari)",
        bankAccountLabel: "Rekening bank target",
        statementRefLabel: "Referensi rekening koran",
        statementDateLabel: "Tanggal mutasi",
        openingBalLabel: "Saldo awal (IDR)",
        closingBalLabel: "Saldo akhir (IDR)",
        csvLabel: "Isi CSV (ValueDate,Direction,Amount,BankReference,Counterparty,Description)",
        csvHelper: "Sidik jari per baris dicegah terimpor dua kali sehingga baris tidak pernah melunasi kliring lebih dari sekali.",
        importCta: "Impor rekening koran",
        importing: "Mengimpor...",
      },
      reconcilePanel: {
        matchAction: "Rekonsiliasi baris",
        targetPaymentLabel: "Pembayaran di kliring 1120",
        postingDateLabel: "Tanggal pembukuan (1120 -> 1110)",
        matchAmountLabel: "Nominal padanan (IDR)",
        confirmMatch: "Konfirmasi & posting jurnal",
        matching: "Memposting rekonsiliasi...",
        cancelMatch: "Batal",
        noEligiblePayments: "Tidak ada pembayaran berstatus Dirilis / Sebagian Terekonsiliasi pada rekening ini.",
        reverseCta: "Balikkan padanan",
        reversing: "Membalikkan...",
        reverseReasonLabel: "Alasan pembalikan",
        defaultReverseReason: "Koreksi pencocokan rekening koran bank",
      },
      bankConfig: {
        title: "Konfigurasi rekening bank operasional",
        accountCodeLabel: "Kode rekening",
        bankNameLabel: "Nama bank",
        branchNameLabel: "Cabang",
        accountNumberLabel: "Nomor rekening",
        holderNameLabel: "Atas nama",
        glCashLabel: "Akun buku besar kas & bank (1110)",
        glClearingLabel: "Akun buku besar kliring keluar (1120)",
        saveCta: "Simpan rekening bank",
        saving: "Menyimpan...",
        clearingProofTitle: "Pembuktian saldo kliring keluar 1120",
        glClearingBalance: "Saldo kredit neto akun 1120 di buku besar",
        subledgerClearingBalance: "Total sisa kliring pembayaran dirilis",
        discrepancyLabel: "Selisih buku besar vs buku pembantu",
        glCashBalance: "Saldo neto kas & bank 1110",
      },
      detail: {
        sheetLabel: "Rincian penyelesaian pembayaran",
        closeLabel: "Tutup panel rincian pembayaran",
        headerPayment: "Pembayaran & pembuat",
        headerBankBeneficiary: "Rekening sumber & penerima",
        headerAmounts: "Total & saldo kliring",
        stageBannerSimulated: "Tahap 1/2: Berkas simulasi tidak memengaruhi buku besar atau saldo AP sampai dirilis independen.",
        stageBannerReleased: "Tahap 3 (Kliring terbuka): jurnal sudah diposting; menunggu padanan mutasi bank.",
        stageBannerReconciled: "Tahap 4 (Selesai): Kliring Keluar 1120 telah ditutup bersih ke Kas 1110.",
        stageBannerRejected: "Dibatalkan bank: jurnal kompensasi membuka kembali tagihan pemasok.",
        allocationsTitle: "Alokasi faktur hutang pemasok",
        colPayableNo: "Nomor AP",
        colInvoiceNo: "Faktur pemasok",
        colBefore: "Terbuka sebelum",
        colAllocated: "Dialokasikan",
        colAfter: "Sisa setelah",
        instructionsTitle: "Berkas instruksi simulasi (Non-Live · 0 buku besar)",
        noInstructions: "Belum ada berkas simulasi dibuat.",
        simulateFileBtn: "Hasilkan berkas simulasi (0 buku besar)",
        simulatingFile: "Membuat simulasi...",
        simulationWarningBadge: "SIMULASI · BUKAN TRANSFER LANGSUNG",
        submitBtn: "Ajukan rilis penyetuju kedua",
        submitting: "Mengajukan...",
        releaseTitle: "Otorisasi rilis pembayaran independen",
        releaseRefLabel: "Referensi rilis bank / batch token",
        postingDateLabel: "Tanggal pembukuan rilis",
        releaseBtn: "Rilis & posting jurnal",
        releasing: "Merilis ke kliring...",
        sodHint: "Pemisahan tugas: pembuat dan pengaju usulan tidak dapat merilis pembayarannya sendiri.",
        noReleasePermHint: "Pembayaran hanya dapat dirilis oleh pengguna lain dengan wewenang persetujuan atau posting.",
        rejectTitle: "Catat penolakan bank",
        rejectReasonLabel: "Alasan penolakan bank",
        rejectBtn: "Tolak & pulihkan saldo AP",
        rejecting: "Membalikkan rilis...",
        defaultRejectReason: "Ditolak bank kliring: data rekening tujuan tidak valid",
        matchesSectionTitle: "Jejak padanan rekening koran (BMK)",
        journalLabel: "Jurnal rilis 1120",
        reversalJournalLabel: "Jurnal pembalikan",
      },
      statusLabels: {
        DRAFT: "Draf usulan",
        PENDING_RELEASE: "Menunggu rilis (0 buku besar)",
        RELEASED: "Dirilis ke kliring (1120)",
        PARTIALLY_RECONCILED: "Sebagian terekonsiliasi",
        RECONCILED: "Terekonsiliasi penuh",
        BANK_REJECTED: "Ditolak bank (dibalik)",
        CANCELLED: "Dibatalkan",
      },
      statementLineStatusLabels: {
        UNMATCHED: "Belum dipadankan",
        PARTIALLY_MATCHED: "Sebagian padan",
        MATCHED: "Sudah padan",
        IGNORED: "Diabaikan",
      },
      matchStatusLabels: {
        POSTED: "Diposting (1120 -> 1110)",
        REVERSED: "Dibalik",
      },
      methodLabels: {
        BANK_TRANSFER_IDR: "Transfer bank (IDR)",
        CLEARING_RTGS: "SKN / RTGS",
        BIFAST_IDR: "BI-FAST (IDR)",
      },
      errors: {
        four_eyes_violation:
          "Anda tidak dapat merilis pembayaran yang Anda buat atau ajukan sendiri.",
        release_reference_required:
          "Referensi otorisasi rilis wajib diisi sebelum memposting ke Kliring Keluar.",
        payable_payment_blocked:
          "Tagihan pemasok yang dipilih sedang diblokir untuk pembayaran.",
        allocation_exceeds_open_payable:
          "Nominal alokasi melebihi sisa saldo AP terbuka (atau sudah dipesan pada usulan pembayaran lain).",
        duplicate_bank_statement_reference:
          "Referensi rekening koran ini sudah pernah diimpor pada rekening bank tersebut.",
        duplicate_bank_statement_line:
          "Baris transaksi mutasi bank terdeteksi duplikat (sidik jari sama) dan ditolak demi mencegah pelunasan ganda.",
        payment_already_reconciled_reverse_match_first:
          "Balikkan padanan rekonsiliasi bank terlebih dahulu sebelum mencatat penolakan bank atas pembayaran dirilis.",
        period_closed:
          "Periode akuntansi pada tanggal posting transaksi berstatus DITUTUP.",
        insufficient_entity_permission:
          "Izin entitas aktif Anda tidak mencukupi untuk tindakan pembayaran atau rekonsiliasi ini.",
      },
    },
    salesOrders: {
      pageTitle: "Pesanan penjualan",
      lead: "Buat pesanan pelanggan, periksa ketersediaan stok dan pajak, lalu ajukan persetujuan di satu tempat.",
      backToOverview: "Ringkasan perusahaan",
      refreshButton: "Segarkan",
      readOnlyBanner:
        "Mode hanya-baca: akun Anda berwenang melihat komitmen penjualan pada entitas ini, namun mutasi draf atau persetujuan memerlukan izin kelola/setujui penjualan aktif.",
      od09PolicyBanner:
        "Aturan harga pesanan: harga dan kuantitas wajib positif dengan diskon terkunci pada nol dan tanpa penimpaan batas kredit otomatis; nomor pesanan penjualan resmi diterbitkan hanya setelah persetujuan independen.",
      policyToggleShow: "Lihat aturan harga pesanan",
      policyToggleHide: "Sembunyikan aturan",
      statsAriaLabel: "Metrik ringkasan pesanan penjualan dan komitmen",
      policyCards: {
        rule1Title: "1. Kelayakan pelanggan & barang",
        rule1Body: "Pelanggan berstatus AKTIF dengan hak jual perusahaan; barang harus aktif & diizinkan untuk penjualan beserta konversi satuan pasti.",
        rule2Title: "2. Aturan harga pesanan",
        rule2Body: "Kuantitas dan harga satuan harus lebih dari nol. Diskon dan pengabaian batas kredit secara otomatis tidak tersedia.",
        rule3Title: "3. Ketersediaan stok & pajak keluaran",
        rule3Body: "Menampilkan saldo stok tersedia tanpa memotong atau mengunci stok, disertai PPN Keluaran bertanggal efektif.",
        rule4Title: "4. Revisi terkunci & kontrol pemenuhan",
        rule4Body: "Setiap persetujuan mengunci versi secara permanen; amandemen atau pembatalan tidak dapat mengurangi kuantitas yang sudah dipesan atau dikirim.",
      },
      stats: {
        approvedTotalValue: "Komitmen disetujui aktif",
        pendingApprovalCount: "Antrean penyetuju kedua",
        approvedCount: "Pesanan penjualan sah",
        totalOrderedBaseQty: "Total unit basis dipesan",
      },
      tabListLabel: "Navigasi panel pesanan penjualan",
      tabs: {
        orders: "Daftar & rincian SO",
        editor: "Editor SO & revisi",
        queue: "Antrean persetujuan penyetuju kedua",
      },
      composer: {
        newDraftCta: "Buat pesanan penjualan baru",
        titleCreate: "Pesanan penjualan baru",
        titleEditDraft: "Draf pesanan penjualan",
        titleEditAmendment: "Ubah draf revisi amandemen",
        customerLabel: "Pelanggan",
        orderDateLabel: "Tanggal pesanan",
        requestedDateLabel: "Target tanggal kirim",
        termsDaysLabel: "Termin pembayaran (hari)",
        customerRefLabel: "Nomor pesanan pelanggan",
        customerRefPlaceholder: "PO-CUST-2026-001",
        deliveryAddressLabel: "Alamat pengiriman",
        deliveryAddressPlaceholder: "Jl. raya industri jababeka blok C-12, bekasi",
        changeReasonLabel: "Alasan perubahan revisi",
        changeReasonPlaceholder: "Contoh: penyesuaian jadwal kirim dan volume baris 1",
        notesLabel: "Catatan",
        notesPlaceholder: "Syarat pengiriman atau instruksi khusus pelanggan",
        od09BannerNote: "Aturan harga pesanan aktif: diskon terkunci pada Rp 0; penimpaan batas kredit otomatis dinonaktifkan.",
        linesTitle: "Baris",
        addLineBtn: "Tambah baris",
        removeLineBtn: "Hapus",
        colItem: "Barang",
        colUom: "Satuan",
        colQty: "Kuantitas",
        colPrice: "Harga satuan (IDR)",
        colTax: "Pajak",
        colTotal: "Subtotal + pajak",
        colStockAvail: "Info stok (basis)",
        stockAvailBadge: "Tersedia",
        stockOnHandPrefix: "di gudang",
        stockAvailablePrefix: "tersedia",
        noTaxOption: "Tanpa pajak (0%)",
        subtotalLabel: "Subtotal DPP",
        taxTotalLabel: "Total PPN keluaran",
        grandTotalLabel: "Total komitmen SO",
        totalBaseQtyLabel: "Total kuantitas basis",
        saveDraftCta: "Simpan draf SO",
        saving: "Menyimpan...",
        resetEditorBtn: "Batal / reset editor",
        noEligibleMaster: "Pelanggan aktif atau barang layak jual belum tersedia pada perusahaan ini.",
      },
      tables: {
        ordersTitle: "Buku besar pesanan penjualan perusahaan",
        emptyOrders: "Belum ada pesanan penjualan pada filter ini.",
        searchPlaceholder: "Cari nomor SO, draf, referensi, atau pelanggan...",
        statusFilterAll: "Semua status",
        colOrderDoc: "Nomor SO / draf & tanggal",
        colCustomerRef: "Pelanggan & pengiriman",
        colDatesTerms: "Kirim & termin",
        colRevisionAmount: "Revisi & nilai total",
        colStatus: "Status & pemenuhan",
        colAction: "Tindakan",
        detailCta: "Detail & revisi",
        queueTitle: "Antrean persetujuan independen",
        emptyQueue: "Tidak ada revisi pesanan penjualan yang menunggu persetujuan saat ini.",
        submittedByPrefix: "Diajukan:",
        revPrefix: "Rev",
        baseQtyShort: "Basis:",
        taxPrefix: "PPN:",
        openRevTag: "Revisi terbuka",
      },
      detail: {
        titlePrefix: "Rincian pesanan penjualan",
        closeLabel: "Tutup panel rincian",
        headerCustomer: "Pelanggan & alamat kirim",
        headerScheduleTerms: "Jadwal, referensi & termin",
        headerAmounts: "Ringkasan nilai & hash versi",
        refPrefix: "Ref PO:",
        termsSuffix: "hari",
        requestedPrefix: "Target Kirim:",
        subtotalPrefix: "DPP:",
        taxPrefix: "PPN Keluaran:",
        hashLabel: "SHA-256 versi",
        linesTitle: "Daftar barang & pajak revisi",
        colLineItem: "Barang & keterangan",
        colLineQtyBase: "Qty & konversi basis",
        colLinePriceTax: "Harga satuan & pajak",
        colLineTotal: "Jumlah baris",
        diffTitle: "Perbandingan perubahan dari revisi sebelumnya",
        diffHeaderTitle: "Perubahan header komersial",
        diffNoHeaderChanges: "Tidak ada perubahan kolom header komersial.",
        diffGrandTotalDelta: "Selisih nilai total",
        diffBaseQtyDelta: "Selisih kuantitas basis",
        approvalBannerDraft: "Status Draf: belum dibekukan dan belum memiliki nomor SO resmi; dapat diedit atau diajukan untuk persetujuan.",
        approvalBannerPending: "Menunggu persetujuan independen: pesanan terkunci dan tidak dapat diubah.",
        sodHint: "Pemisahan tugas: pembuat atau pengaju revisi tidak dapat menyetujui atau menolak pengajuannya sendiri.",
        noApprovePermHint: "Anda memerlukan wewenang persetujuan penjualan sebagai penyetuju independen untuk memutuskan revisi ini.",
        decisionReasonLabel: "Alasan keputusan persetujuan / penolakan",
        decisionReasonPlaceholder: "Catat alasan keputusan komersial atau koreksi yang diminta",
        approveCta: "Setujui & terbitkan SO",
        rejectCta: "Tolak revisi",
        deciding: "Memproses Keputusan...",
        submitCta: "Ajukan persetujuan penyetuju kedua",
        submitting: "Mengajukan...",
        editDraftCta: "Edit draf revisi ini",
        amendTitle: "Ajukan revisi amandemen baru (rev +1)",
        amendReasonLabel: "Alasan amandemen komersial",
        amendReasonPlaceholder: "Contoh: perubahan alamat gudang atau penambahan kuantitas",
        amendCta: "Buat draf amandemen",
        amending: "Membuat Amandemen...",
        closeOrCancelTitle: "Tutup singkat atau batalkan pesanan",
        closeOrCancelReasonLabel: "Alasan penutupan / pembatalan resmi",
        closeOrCancelReasonPlaceholder: "Alasan resmi pengakhiran atau pembatalan pesanan",
        closeCta: "Tutup pesanan (Short-Close)",
        cancelCta: "Batalkan pesanan",
        processingAction: "Memproses...",
        revisionHistoryTitle: "Pilih revisi terkunci / aktif",
        selectRevLabel: "Revisi ditampilkan",
        approvedByPrefix: "Diputus:",
        diffFieldNames: {
          customer: "Pelanggan",
          orderDate: "Tanggal SO",
          requestedDeliveryDate: "Target kirim",
          deliveryAddress: "Alamat kirim",
          paymentTermsDays: "Termin (hari)",
          customerReference: "Ref PO pelanggan",
        },
        diffChangeLabels: {
          ADDED: "Ditambahkan",
          REMOVED: "Dihapus",
          MODIFIED: "Diubah",
          UNCHANGED: "Tetap",
        },
      },
      statusLabels: {
        DRAFT: "Draf",
        PENDING_APPROVAL: "Menunggu persetujuan",
        APPROVED: "Disetujui (komitmen)",
        CLOSED: "Ditutup",
        CANCELLED: "Dibatalkan",
      },
      revisionStatusLabels: {
        DRAFT: "Draf",
        PENDING_APPROVAL: "Menunggu persetujuan",
        APPROVED: "Disetujui",
        REJECTED: "Ditolak",
        SUPERSEDED: "Digantikan",
        CANCELLED: "Dibatalkan",
      },
      fulfillmentLabels: {
        NOT_APPLICABLE: "Belum aktif",
        NOT_FULFILLED: "Belum direservasi",
        PARTIALLY_RESERVED: "Sebagian direservasi",
        FULLY_RESERVED: "Semua direservasi",
        PARTIALLY_DISPATCHED: "Sebagian dikirim",
        FULLY_DISPATCHED: "Terkirim penuh",
        SHORT_CLOSED: "Ditutup singkat",
      },
      errors: {
        four_eyes_self_approval_forbidden:
          "Pemisahan tugas: pengaju revisi pesanan penjualan tidak boleh menyetujui pengajuannya sendiri.",
        od09_sales_discount_policy_unresolved:
          "Diskon komersial (> 0) belum diaktifkan sampai aturan harga disetujui.",
        od09_credit_limit_policy_unresolved:
          "Penimpaan batas kredit otomatis diblokir sampai kebijakan kredit disetujui.",
        so_has_downstream_fulfillment:
          "Pesanan tidak dapat dibatalkan atau dikurangi di bawah kuantitas stok yang sudah direservasi/dikirim.",
        customer_not_eligible:
          "Pelanggan yang dipilih berstatus nonaktif atau tidak memiliki hak jual pada entitas hukum ini.",
        item_not_sales_eligible:
          "Barang yang dipilih berstatus nonaktif atau dibatasi agar tidak dijual pada entitas hukum ini.",
        tax_code_direction_not_output:
          "Pesanan penjualan hanya dapat menggunakan kode pajak PPN Keluaran (OUTPUT).",
        tax_code_not_effective_on_date:
          "Kode pajak keluaran yang dipilih tidak aktif/efektif pada tanggal pesanan.",
        invalid_quantity_or_price:
          "Kuantitas dan harga satuan pada setiap baris wajib bernilai positif (> 0).",
        so_revision_frozen_immutable:
          "Revisi ini telah dibekukan dan tidak dapat diubah lagi.",
        duplicate_so_number:
          "Nomor SO tersebut sudah digunakan pada entitas ini.",
        insufficient_entity_permission:
          "Izin entitas aktif Anda tidak mencukupi untuk tindakan penjualan ini.",
      },
    },
    fulfillment: {
      heading: "Pemenuhan SO, reservasi stok, pick & pengiriman",
      lead:
        "Alokasikan stok bebas terhadap pesanan penjualan resmi, konfirmasi pengambilan gudang, dan kirim pengiriman dengan jurnal harga pokok rata-rata tertimbang.",
      backToEntityLink: "Kembali ke ringkasan",
      refreshButton: "Segarkan",
      refreshing: "Menyegarkan...",
      loading: "Memuat antrean pemenuhan penjualan, reservasi lokasi, dan pengiriman...",
      accessDeniedHeading: "Akses pemenuhan & pengiriman ditolak",
      accessDeniedBody:
        "Akun Anda tidak memiliki izin persediaan atau penjualan aktif pada entitas hukum ini.",
      readOnlyBanner:
        "Mode baca saja: Anda dapat memantau progres pemenuhan dan surat jalan pada entitas ini, namun reservasi, pengambilan, dan pengiriman memerlukan hak mengelola persediaan.",
      od10PolicyBanner:
        "Hanya stok bebas pada zona penyimpanan dan pengiriman yang dapat direservasi atau dikirim; pengiriman memotong stok dan memposting jurnal Dr 5100 HPP / Cr 1300 Persediaan.",
      policyToggleShow: "Lihat aturan reservasi stok",
      policyToggleHide: "Sembunyikan aturan",
      policyCards: {
        rule1Title: "1. Larangan stok tertahan & negatif",
        rule1Body:
          "Stok karantina (QUALITY_INSPECTION), diblokir (BLOCKED), atau lot kedaluwarsa tidak memiliki ketersediaan pemenuhan dan ditolak secara deterministik.",
        rule2Title: "2. Reservasi stok",
        rule2Body:
          "Total reservasi tidak dapat melampaui saldo bebas lokasi maupun sisa kuantitas pesanan; stok yang sudah direservasi untuk pesanan lain tidak dapat dialokasikan lagi.",
        rule3Title: "3. Pengiriman parsial & HPP Rata-Rata tertimbang",
        rule3Body:
          "Pengiriman mengonsumsi reservasi, menurunkan saldo fisik & reservasi secara sinkron, mencatat mutasi MOV, dan memposting jurnal GL Dr 5100 HPP / Cr 1300 Persediaan.",
        rule4Title: "4. Perlindungan komitmen & bukti serah terima",
        rule4Body:
          "SO dengan reservasi aktif atau pengiriman parsial tidak dapat dibatalkan; konfirmasi serah terima mencatat penerima dan nomor bukti POD pada surat jalan.",
      },
      statsAriaLabel: "Ringkasan metrik pemenuhan pesanan penjualan",
      stats: {
        openOrderRemainingBaseQty: "Sisa unit SO belum terkirim",
        activeReservedBaseQty: "Unit direservasi aktif (RSV)",
        pickedReadyToDispatchBaseQty: "Unit terambil siap kirim",
        totalDispatchedCogsAmount: "Total HPP terkirim",
      },
      tabListLabel: "Mode kerja pemenuhan dan pengiriman",
      tabs: {
        orders: "Antrean pemenuhan SO",
        reservationsAndPicks: "Reservasi & pick gudang",
        shipments: "Pengiriman, HPP & bukti kirim",
      },
      ordersPanel: {
        title: "Pesanan penjualan disetujui & alokasi lokasi stok bebas",
        empty: "Belum ada pesanan penjualan berstatus Disetujui pada perusahaan ini.",
        colSoCustomer: "Nomor SO & pelanggan",
        colLineItem: "Baris barang & kebijakan lot",
        colProgressQty: "Dipesan · reservasi · terkirim",
        colAvailBins: "Lokasi & lot bebas (UNRESTRICTED)",
        colAction: "Tindakan",
        orderedPrefix: "Dipesan:",
        reservedPrefix: "Reservasi:",
        dispatchedPrefix: "Terkirim:",
        remainingReservePrefix: "Sisa Alokasi:",
        avgCostPrefix: "HPP Rata-rata:",
        availPrefix: "Tersedia:",
        lotPrefix: "Lot:",
        lotPolicyLabels: {
          NONE: "Tanpa lot",
          OPTIONAL: "Lot opsional",
          REQUIRED: "Wajib lot",
        },
        noEligibleBins: "Tidak ada saldo UNRESTRICTED tersedia",
        reserveBtn: "Reservasi stok",
        drawerTitlePrefix: "Alokasi reservasi stok untuk",
        selectLocationLotLabel: "Pilih lokasi & lot stok bebas (UNRESTRICTED)",
        reserveQtyLabel: "Kuantitas basis direservasi",
        notesLabel: "Catatan reservasi gudang",
        notesPlaceholder: "Alokasi pengiriman tahap pertama",
        submitReserveCta: "Simpan reservasi stok (RSV)",
        reserving: "Mereservasi...",
        cancelDrawerBtn: "Batal",
      },
      picksPanel: {
        reservationsTitle: "Reservasi stok SO aktif (inventory.stock_reservations)",
        emptyReservations: "Belum ada reservasi stok penjualan pada perusahaan ini.",
        colRsvDoc: "Nomor RSV & status",
        colSoLineItem: "SO & barang",
        colLocLot: "Gudang · lokasi · lot",
        colReservedBalances: "Direservasi · terpakai · sisa",
        colAction: "Tindakan",
        remainingPrefix: "Sisa RSV:",
        inPickPrefix: "Di Pick:",
        unallocPrefix: "Siap Pick:",
        releaseBtn: "Lepas RSV",
        releasing: "Melepas...",
        createPickQuickBtn: "Buat & konfirmasi pengambilan",
        creatingPick: "Membuat Pick...",
        picksTitle: "Perintah pengambilan gudang (fulfillment.pick_orders)",
        emptyPicks: "Belum ada dokumen pengambilan (Pick Order) pada perusahaan ini.",
        colPickDoc: "Nomor pick & tanggal",
        colSoWarehouse: "SO & gudang",
        colPickLines: "Rincian lokasi & barang",
        colPickQty: "Diminta · diambil · terkirim",
        reqPrefix: "Diminta:",
        pickedPrefix: "Diambil:",
        dispatchedPrefix: "Terkirim:",
        remPrefix: "Sisa:",
        maxPrefix: "Maks:",
        confirmPickBtn: "Konfirmasi pick",
        confirmingPick: "Mengonfirmasi...",
        openDispatchDrawerBtn: "Kirim surat jalan",
        dispatchDrawerTitlePrefix: "Pengiriman surat jalan & posting HPP dari",
        dispatchDateLabel: "Tanggal pengiriman",
        deliveryNoteLabel: "Nomor surat jalan (referensi fisik)",
        deliveryNotePlaceholder: "mis. SJ-JKT-2026-001",
        carrierNameLabel: "Ekspedisi / armada pengangkut",
        carrierNamePlaceholder: "mis. armada internal / JNE trucking",
        vehicleLabel: "Nomor kendaraan / resi",
        vehiclePlaceholder: "mis. B 9412 TCD",
        dispatchQtyLabel: "Kuantitas basis dikirim sekarang",
        projectedCogsPrefix: "Estimasi posting HPP:",
        submitDispatchCta: "Sahkan pengiriman & posting HPP",
        dispatching: "Mengirim & Memposting...",
      },
      shipmentsPanel: {
        title: "Buku Besar Pengiriman Penjualan, Mutasi Stok & Jurnal HPP (fulfillment.shipments)",
        empty: "Belum ada pengiriman penjualan pada perusahaan ini.",
        colShipmentDoc: "Nomor SHP & tanggal kirim",
        colCustomerDelivery: "Pelanggan, tujuan & surat jalan",
        colItemsQty: "Barang, lokasi & kuantitas kirim",
        colCogsLedger: "Nilai HPP & tautan buku besar",
        colStatusEvidence: "Status & bukti serah terima (POD)",
        colAction: "Tindakan",
        sjPrefix: "Surat Jalan:",
        movementPrefix: "Mutasi:",
        journalPrefix: "Jurnal buku besar:",
        podPrefix: "POD:",
        openDeliverDrawerBtn: "Konfirmasi POD",
        deliverDrawerTitlePrefix: "Konfirmasi bukti serah terima pelanggan —",
        confirmedByLabel: "Nama penerima di lokasi pelanggan",
        confirmedByPlaceholder: "mis. tari wibowo (bagian penerimaan)",
        evidenceRefLabel: "Nomor bukti serah terima / POD tertandatangan",
        evidenceRefPlaceholder: "mis. POD-GRN-2026-001",
        submitDeliverCta: "Simpan bukti serah terima (DELIVERED)",
        confirmingDelivery: "Menyimpan...",
      },
      statusLabels: {
        ACTIVE: "Reservasi aktif",
        PARTIALLY_CONSUMED: "Terpakai sebagian",
        FULFILLED: "Terpenuhi penuh",
        RELEASED: "Dilepas",
        OPEN: "Terbuka (menunggu pick)",
        PICKED: "Sudah diambil (siap kirim)",
        DISPATCHED: "Terkirim (dalam perjalanan)",
        DELIVERED: "Terkirim & diterima (POD)",
        CANCELLED: "Dibatalkan",
      },
      errors: {
        od10_insufficient_available_stock:
          "Stok bebas pada lokasi atau lot tidak mencukupi untuk kuantitas yang diminta.",
        od10_restricted_stock_not_reservable:
          "Stok berstatus inspeksi mutu atau diblokir tidak dapat direservasi atau dikirim untuk penjualan.",
        lot_required_by_item_policy:
          "Barang ini mewajibkan pemilihan nomor lot stok aktif untuk reservasi dan pengiriman.",
        lot_expired_for_fulfillment:
          "Lot stok yang dipilih telah melewati tanggal kedaluwarsa dan tidak dapat digunakan.",
        so_not_approved_for_fulfillment:
          "Hanya pesanan penjualan berstatus APPROVED dengan nomor SO resmi yang dapat dipenuhi.",
        fulfillment_exceeds_ordered_quantity:
          "Total kuantitas reservasi dan pengiriman tidak boleh melebihi kuantitas pesanan yang disetujui.",
        reservation_locked_by_active_pick:
          "Reservasi sedang dialokasikan pada perintah pengambilan (Pick Order) aktif dan tidak dapat dilepas.",
        pick_not_ready_for_dispatch:
          "Perintah pengambilan (Pick Order) harus dikonfirmasi (PICKED) terlebih dahulu sebelum pengiriman.",
        dispatch_exceeds_picked_quantity:
          "Kuantitas pengiriman tidak boleh melebihi sisa kuantitas yang telah diambil pada Pick Order.",
        shipment_already_delivered:
          "Bukti serah terima (POD) untuk pengiriman ini sudah pernah dikonfirmasi.",
        insufficient_entity_permission:
          "Izin entitas aktif Anda tidak mencukupi untuk operasi pemenuhan gudang ini.",
      },
    },
    billing: {
      heading: "Penagihan pelanggan, pajak keluaran & piutang",
      lead:
        "Terbitkan faktur penjualan berdasarkan pengiriman yang memenuhi syarat, tetapkan pajak keluaran perusahaan, posting jurnal piutang dan pendapatan yang seimbang, dan kelola nota kredit.",
      backToEntityLink: "Kembali ke ringkasan",
      refreshButton: "Segarkan",
      refreshing: "Menyegarkan...",
      loading: "Memuat kapasitas tagih pengiriman, faktur pelanggan, dan buku pembantu piutang...",
      accessDeniedHeading: "Akses penagihan & piutang ditolak",
      accessDeniedBody:
        "Akun Anda tidak memiliki izin keuangan atau penjualan aktif pada entitas hukum ini.",
      readOnlyBanner:
        "Mode hanya-baca: akun Anda berwenang meninjau faktur dan buku pembantu piutang pada entitas ini, namun penyusunan draf atau posting memerlukan izin penjualan/keuangan aktif.",
      od07PolicyBanner:
        "Penagihan hanya berdasarkan barang yang sudah terkirim; pajak keluaran mengikuti aturan perusahaan yang berlaku pada tanggal efektif dengan bukti Faktur Pajak atau SKB wajib; faktur yang sudah diposting tidak dapat diubah — koreksi hanya melalui nota kredit.",
      policyToggleShow: "Lihat aturan penagihan",
      policyToggleHide: "Sembunyikan aturan",
      policyCards: {
        rule1Title: "1. Anti-Tagih ganda berbasis pengiriman",
        rule1Body:
          "Faktur hanya dapat menagih sisa kuantitas pengiriman yang belum ditagih; setiap kuantitas terkirim hanya dapat ditagih satu kali.",
        rule2Title: "2. Bukti pajak keluaran wajib",
        rule2Body:
          "Tarif pajak dibaca dari aturan pajak OUTPUT entitas (PPN-OUT-11 / PPN-OUT-EXEMPT); nomor Faktur Pajak atau SKB wajib sebelum posting tanpa pelaporan otomatis.",
        rule3Title: "3. Posting AR + buku besar",
        rule3Body:
          "Pengesahan faktur membuat jurnal seimbang Dr 1200 Piutang / Cr 4100 Pendapatan (+ Cr 2210 PPN Keluaran) serta kartu piutang AR dalam satu transaksi.",
        rule4Title: "4. Faktur permanen & nota kredit kompensasi",
        rule4Body:
          "Faktur terposting bersifat permanen dan tidak dapat diubah atau dihapus; koreksi menggunakan Nota Kredit tertaut dengan referensi Nota Retur.",
      },
      statsAriaLabel: "Ringkasan metrik penagihan pelanggan dan piutang",
      stats: {
        unbilledDispatchedQty: "Unit terkirim siap ditagih",
        openDraftInvoicesCount: "Faktur draf / diajukan",
        postedRevenueNetTotal: "Pendapatan terposting (neto)",
        openReceivablesTotal: "Total piutang terbuka",
      },
      tabListLabel: "Mode kerja penagihan dan piutang",
      tabs: {
        billable: "Siap ditagih",
        invoices: "Faktur & nota kredit",
        receivables: "Buku pembantu piutang",
      },
      billablePanel: {
        title: "Baris pengiriman terkirim dengan kapasitas tagih tersisa",
        empty: "Seluruh pengiriman pada perusahaan ini telah ditagih atau belum ada surat jalan terkirim.",
        colShipmentSo: "Surat jalan & pesanan penjualan",
        colCustomerItem: "Pelanggan & barang",
        colCapacity: "Terkirim · ditagih · siap tagih",
        colUnitPrice: "Harga satuan basis",
        colAction: "Tindakan",
        shippedPrefix: "Terkirim:",
        billedPrefix: "Tertagih:",
        eligiblePrefix: "Siap Tagih:",
        draftInvoiceBtn: "Buat draf faktur",
        drawerTitlePrefix: "Susun draf faktur pelanggan dari",
        cancelBtn: "Batal",
        invoiceDateLabel: "Tanggal faktur",
        dueDateLabel: "Jatuh tempo",
        taxCodeLabel: "Kode pajak keluaran (OUTPUT)",
        evidenceRefLabel: "Referensi faktur pajak / SKB (opsional saat draf)",
        evidenceRefPlaceholder: "mis. FP-010.001-26.00000001",
        billQtyLabel: "Kuantitas ditagih",
        maxPrefix: "Maks:",
        notesLabel: "Catatan faktur",
        notesPlaceholder: "Penagihan parsial pengiriman tahap 1",
        previewSubtotal: "Subtotal DPP",
        previewTax: "Pajak keluaran",
        previewGrandTotal: "Total tagihan",
        submitDraftCta: "Simpan draf faktur",
        creatingDraft: "Menyimpan Draf...",
      },
      invoicesPanel: {
        title: "Buku besar faktur penjualan & nota kredit (billing.customer_invoices)",
        empty: "Belum ada faktur pelanggan atau nota kredit pada perusahaan ini.",
        colDocType: "Dokumen & tanggal",
        colCustomerSo: "Pelanggan & SO",
        colTaxEvidence: "Klasifikasi pajak & bukti",
        colAmounts: "DPP · pajak · total",
        colStatusLedger: "Status & tautan buku besar",
        colAction: "Tindakan",
        subtotalPrefix: "DPP:",
        taxPrefix: "Pajak:",
        evidencePrefix: "Bukti:",
        journalPrefix: "Jurnal:",
        creditOfPrefix: "Kredit atas:",
        submitBtn: "Ajukan ke keuangan",
        submitting: "Mengajukan...",
        cancelBtn: "Batalkan",
        cancelling: "Membatalkan...",
        postBtn: "Posting AR & buku besar",
        creditBtn: "Nota kredit",
        postDrawerTitlePrefix: "Konfirmasi posting permanen faktur",
        postWarningBanner:
          "Tindakan ini permanen: faktur akan terkunci, jurnal yang seimbang diposting, dan kartu piutang diterbitkan.",
        postEvidenceLabel: "Nomor bukti faktur pajak / SKB (wajib)",
        postEvidencePlaceholder: "mis. FP-010.001-26.00000001 atau SKB-2026-01",
        postPreviewHeader: "Pratinjau jurnal buku besar",
        glPreviewDrAr: "Piutang usaha (kontrol AR)",
        glPreviewCrRevenue: "Cr 4100 pendapatan penjualan",
        glPreviewCrOutputVat: "Cr 2210 PPN keluaran",
        confirmPostCta: "Sahkan & posting permanen",
        posting: "Memposting AR & buku besar...",
        creditDrawerTitlePrefix: "Terbitkan nota kredit kompensasi atas",
        creditDateLabel: "Tanggal nota kredit",
        creditEvidenceLabel: "Referensi nota retur / bukti pajak (wajib)",
        creditEvidencePlaceholder: "mis. NR-2026-0001",
        creditQtyLabel: "Kuantitas dikreditkan",
        creditMaxPrefix: "Sisa:",
        creditNotesLabel: "Alasan koreksi / retur",
        creditNotesPlaceholder: "Penyesuaian kuantitas atau kualitas pengiriman",
        confirmCreditCta: "Sahkan & posting nota kredit",
        postingCredit: "Memposting Nota Kredit...",
      },
      receivablesPanel: {
        title: "Buku pembantu piutang pelanggan (ar.customer_receivables)",
        empty: "Belum ada saldo piutang pelanggan terposting pada perusahaan ini.",
        colArDoc: "Nomor AR & faktur",
        colCustomer: "Pelanggan",
        colDates: "Tanggal & jatuh tempo",
        colOriginalCredited: "Awal · kredit · diterima",
        colOpenBalance: "Saldo piutang terbuka",
        colStatusGl: "Status & jurnal buku besar",
        originalPrefix: "Awal:",
        creditedPrefix: "Kredit:",
        receivedPrefix: "Bayar:",
        duePrefix: "Tempo:",
      },
      docTypeLabels: {
        INVOICE: "Faktur penjualan",
        CREDIT_NOTE: "Nota kredit",
      },
      statusLabels: {
        DRAFT: "Draf",
        SUBMITTED: "Diajukan",
        POSTED: "Terposting",
        CANCELLED: "Dibatalkan",
      },
      arStatusLabels: {
        OPEN: "Terbuka",
        PARTIALLY_SETTLED: "Sebagian Lunas/Kredit",
        SETTLED: "Lunas",
        CREDITED: "Dikreditkan penuh",
      },
      errors: {
        billing_exceeds_shipped_capacity:
          "Kuantitas penagihan melebihi sisa pengiriman yang belum ditagih.",
        billing_tax_evidence_required:
          "Nomor bukti Faktur Pajak atau SKB fasilitas wajib diisi sebelum posting.",
        billing_credit_tax_evidence_required:
          "Referensi Nota Retur wajib diisi saat menerbitkan Nota Kredit atas faktur kena pajak.",
        billing_credit_exceeds_invoiced_qty:
          "Kuantitas Nota Kredit melebihi sisa kuantitas faktur yang dapat dikreditkan.",
        ar_credit_exceeds_open_amount:
          "Nilai nota kredit melebihi sisa saldo piutang yang terbuka.",
        gl_period_closed:
          "Periode akuntansi untuk tanggal faktur/nota kredit sudah ditutup (CLOSED).",
        gl_period_not_found:
          "Periode akuntansi untuk tanggal dokumen tidak ditemukan atau tidak terbuka.",
        insufficient_entity_permission:
          "Izin entitas aktif Anda tidak mencukupi untuk operasi penagihan/posting ini.",
      },
    },
    receivables: {
      heading: "Penerimaan pelanggan, alokasi & umur piutang",
      lead:
        "Impor mutasi bank masuk (CREDIT), konfirmasi penerimaan pelanggan (Dr 1110 Kas/Bank / Cr 1200 Piutang Usaha), alokasikan ke satu atau beberapa faktur terbuka sambil melacak dana belum dialokasikan, dan tinjau Umur Piutang yang terekonsiliasi dengan GL 1200.",
      backToEntityLink: "Kembali ke ringkasan",
      refreshButton: "Segarkan",
      refreshing: "Menyegarkan...",
      loading: "Memuat mutasi bank masuk, penerimaan pelanggan, dan umur piutang...",
      accessDeniedHeading: "Akses penerimaan & umur piutang ditolak",
      accessDeniedBody:
        "Akun Anda tidak memiliki izin keuangan atau penjualan aktif pada entitas hukum ini.",
      readOnlyBanner:
        "Mode baca saja: Anda dapat meninjau penerimaan dan umur piutang pada entitas ini, namun impor mutasi, konfirmasi, alokasi, dan pembalikan memerlukan hak posting jurnal.",
      od09PolicyBanner:
        "Penerimaan wajib berasal dari mutasi bank masuk (CREDIT) anti-duplikasi; total alokasi tidak dapat melebihi penerimaan maupun saldo faktur; dana belum dialokasikan tetap tercatat eksplisit hingga dialokasikan.",
      policyToggleShow: "Lihat aturan alokasi penerimaan",
      policyToggleHide: "Sembunyikan aturan",
      policyCards: {
        rule1Title: "1. Anti-Duplikasi mutasi bank masuk",
        rule1Body:
          "Setiap baris mutasi CREDIT dilindungi sidik jari digital sehingga satu transaksi bank tidak dapat diakui dua kali.",
        rule2Title: "2. Konservasi jumlah & dana belum dialokasikan",
        rule2Body:
          "Total alokasi <= nilai penerimaan dan <= sisa saldo faktur; kelebihan bayar tercatat eksplisit sebagai Saldo Belum Dialokasikan (Unapplied).",
        rule3Title: "3. Rekonsiliasi kontrol buku besar 1200",
        rule3Body:
          "Saldo GL 1200 Piutang Usaha selalu seimbang dengan Total Piutang Terbuka dikurangi Total Penerimaan Belum Dialokasikan.",
        rule4Title: "4. Pembalikan kompensasi (reversal)",
        rule4Body:
          "Pembatalan penerimaan memposting jurnal pembalik Dr 1200 / Cr 1110, memulihkan saldo faktur, dan membuka kembali baris mutasi bank.",
      },
      statsAriaLabel: "Ringkasan metrik piutang dan rekonsiliasi buku besar 1200",
      stats: {
        totalOpenReceivables: "Total piutang terbuka",
        totalUnappliedReceipts: "Dana belum dialokasikan",
        netArSubledger: "Piutang neto buku pembantu",
        glArControlBalance: "Saldo kontrol buku besar 1200",
        glReconciledBadge: "Buku besar 1200 cocok dengan buku pembantu",
        glVarianceBadge: "Selisih kontrol buku besar",
      },
      tabListLabel: "Mode kerja penerimaan dan umur piutang",
      tabs: {
        bankAndReceipts: "Mutasi bank (CREDIT)",
        allocations: "Penerimaan & alokasi",
        aging: "Umur piutang (aging)",
      },
      bankPanel: {
        title: "Mutasi rekening koran masuk (kredit bank)",
        empty: "Belum ada baris mutasi bank masuk (CREDIT) yang diimpor pada perusahaan ini.",
        importCsvBtn: "Impor mutasi bank CSV",
        colDateRef: "Tanggal & referensi bank",
        colBankCounterparty: "Rekening & pengirim",
        colAmount: "Nilai mutasi masuk",
        colStatus: "Status rekonsiliasi",
        colAction: "Tindakan",
        confirmReceiptBtn: "Konfirmasi penerimaan",
        importDrawerTitle: "Impor mutasi bank masuk (CSV · Anti-Duplikasi)",
        bankAccountLabel: "Rekening bank perusahaan",
        stmtRefLabel: "Nomor referensi rekening koran",
        stmtDateLabel: "Tanggal rekening koran",
        csvLabel: "Baris CSV (ValueDate,Direction,Amount,BankReference,Counterparty,Description)",
        submitImportCta: "Impor baris mutasi",
        importing: "Mengimpor...",
        cancelBtn: "Batal",
        confirmDrawerTitlePrefix: "Konfirmasi penerimaan & alokasi awal —",
        customerLabel: "Identifikasi pelanggan",
        receiptDateLabel: "Tanggal pembukuan",
        notesLabel: "Catatan penerimaan",
        notesPlaceholder: "Transfer masuk pelunasan faktur",
        initialAllocHeader: "Alokasi Awal ke Faktur Terbuka (Opsional — sisa menjadi Belum Dialokasikan)",
        receivedPrefix: "Diterima:",
        allocatedPrefix: "Dialokasikan:",
        unappliedPrefix: "Belum Dialokasikan:",
        openInvoicePrefix: "Terbuka:",
        noOpenInvoicesForCustomer: "Pelanggan ini belum memiliki faktur terbuka — 100% dana akan dicatat sebagai Saldo Belum Dialokasikan (Unapplied).",
        confirmReceiptCta: "Konfirmasi & posting jurnal",
        confirming: "Memposting...",
      },
      receiptsPanel: {
        title: "Buku besar penerimaan pelanggan & alokasi faktur",
        empty: "Belum ada penerimaan pelanggan terkonfirmasi pada perusahaan ini.",
        colReceiptDoc: "Nomor RCT & tanggal",
        colCustomerBank: "Pelanggan & ref bank",
        colAmounts: "Diterima · dialokasikan · sisa",
        colAllocations: "Rincian alokasi faktur",
        colStatusGl: "Status & jurnal buku besar",
        colAction: "Tindakan",
        receivedPrefix: "Diterima:",
        allocatedPrefix: "Alokasi:",
        unappliedPrefix: "Sisa:",
        bankRefPrefix: "Bank:",
        journalPrefix: "Jurnal:",
        reversalJournalPrefix: "Balik:",
        allocateBtn: "Alokasikan",
        reverseBtn: "Balikkan",
        allocateDrawerTitlePrefix: "Alokasikan sisa penerimaan",
        noOpenInvoicesToAllocate: "Tidak ada faktur terbuka untuk pelanggan ini saat ini.",
        confirmAllocateCta: "Simpan alokasi piutang",
        allocating: "Mengalokasikan...",
        reverseDrawerTitlePrefix: "Pembalikan kompensasi penerimaan",
        reverseDateLabel: "Tanggal pembalikan",
        reverseReasonLabel: "Alasan pembalikan (wajib)",
        reverseReasonPlaceholder: "mis. Kliring ditolak / salah identifikasi pelanggan",
        confirmReverseCta: "Sahkan pembalikan",
        reversing: "Membalikkan...",
      },
      agingPanel: {
        title: "Laporan umur piutang pelanggan",
        empty: "Tidak ada saldo piutang terbuka atau dana belum dialokasikan per tanggal ini.",
        asOfLabel: "Per Tanggal:",
        colCustomer: "Pelanggan",
        colCurrent: "Belum jatuh tempo",
        col1To30: "1–30 Hari",
        col31To60: "31–60 Hari",
        col61To90: "61–90 Hari",
        colOver90: "> 90 Hari",
        colUnapplied: "Belum alokasi",
        colNetAr: "Piutang neto",
        totalRowLabel: "Total perusahaan",
      },
      bankStatusLabels: {
        UNMATCHED: "Belum dikonfirmasi",
        PARTIALLY_MATCHED: "Sebagian dikonfirmasi",
        MATCHED: "Terekonsiliasi",
      },
      receiptStatusLabels: {
        CONFIRMED: "Diterima (belum dialokasikan)",
        PARTIALLY_ALLOCATED: "Sebagian dialokasikan",
        ALLOCATED: "Teralokasi penuh",
        REVERSED: "Dibalikkan",
      },
      errors: {
        duplicate_bank_statement_line:
          "Baris mutasi bank duplikat terdeteksi (sidik jari yang sama sudah pernah diimpor).",
        ar_bank_line_already_recognized:
          "Baris mutasi bank ini sudah diakui sebagai penerimaan pelanggan.",
        ar_allocation_exceeds_unapplied:
          "Total alokasi melebihi sisa dana penerimaan yang belum dialokasikan.",
        ar_allocation_exceeds_open_amount:
          "Jumlah alokasi melebihi sisa saldo terbuka pada faktur tujuan.",
        gl_period_closed:
          "Periode akuntansi untuk tanggal transaksi sudah ditutup (CLOSED).",
        insufficient_entity_permission:
          "Izin entitas aktif Anda tidak mencukupi untuk operasi penerimaan/alokasi ini.",
      },
    },
    reports: {
      heading: "Laporan & tutup buku",
      lead: "Periksa neraca saldo, laba rugi dan neraca, bandingkan akun kontrol dengan catatan pendukung, dan tutup periode.",
      backToEntity: "Kembali ke ringkasan perusahaan",
      readOnlyNotice:
        "Mode baca saja pada entitas aktif: Anda dapat meninjau laporan, menelusuri jurnal akun, dan mengekspor CSV, namun aksi tutup/kunci/buka ulang periode memerlukan izin keuangan terkait.",
      governanceTitle: "Kebijakan saldo awal & pembukaan kembali periode (menunggu persetujuan)",
      governanceBody:
        "Penutupan periode menghentikan posting baru dan merekam tinjauan penutupan yang tidak dapat diubah. Pembukaan kembali hanya dapat dilakukan dari periode yang sudah ditutup dan selalu membutuhkan alasan tertulis; periode yang dikunci tetap tertutup permanen.",
      close: {
        checklistTitle: "Daftar periksa penutupan (berurutan)",
        checklistLoading: "Memuat daftar periksa...",
        required: "Wajib",
        optional: "Opsional",
        status_DONE: "Selesai",
        status_PENDING: "Menunggu tindakan",
        status_BLOCKED: "Belum terpenuhi",
        status_NOT_APPLICABLE: "Tidak ada",
        status_OPTIONAL: "Belum diatur",
        item_PRIOR_PERIODS_CLOSED: "Periode sebelumnya sudah ditutup",
        item_AR_LOCKED: "Kunci A/R (piutang)",
        item_AP_LOCKED: "Kunci A/P (hutang)",
        item_DISPATCHED_UNINVOICED_REVIEWED: "Pengiriman belum difakturkan ditinjau",
        item_RECOGNITION_POSTED: "Pengakuan pendapatan dan beban dibukukan",
        item_STANDARD_COST_VARIANCE_REVIEWED: "Varians biaya standar ditinjau",
        item_FIXED_ASSET_DEPRECIATION: "Penyusutan aset tetap dibukukan",
        item_FX_REVALUATION: "Revaluasi kurs akhir periode",
        item_BALANCE_PROJECTION: "Saldo periode cocok dengan baris jurnal",
        item_TRIAL_BALANCE: "Neraca saldo seimbang",
        item_CONTROL_RECONCILIATIONS: "Akun kontrol cocok dengan subledger",
        openPeriodsPrefix: "Masih terbuka:",
        changedSinceAck: "Daftar berubah sejak ditinjau; tinjau ulang.",
        variancesPrefix: "Selisih:",
        completedBy: "oleh",
        dispatchedTitle: "Pengiriman sampai akhir periode yang belum difakturkan",
        colShipment: "Pengiriman",
        colDate: "Tanggal kirim",
        colCustomer: "Pelanggan",
        colItem: "Barang",
        colOpenQty: "Qty belum difaktur",
        colCogs: "HPP terkait",
        ackNoteLabel: "Catatan tinjauan (wajib)",
        ackButton: "Tandai sudah ditinjau",
        ackBusy: "Menyimpan...",
        ackNoteRequired: "Tuliskan catatan tinjauan.",
        cannotClose: "Selesaikan item wajib di atas sebelum menutup periode.",
        requestsTitle: "Permintaan buka kembali",
        requestsEmpty: "Belum ada permintaan buka kembali.",
        kind_PERIOD_REOPEN: "Periode",
        kind_FISCAL_YEAR_REOPEN: "Tahun buku",
        reqStatus_PENDING: "Menunggu persetujuan",
        reqStatus_APPROVED: "Disetujui",
        reqStatus_REJECTED: "Ditolak",
        reqStatus_CANCELLED: "Dibatalkan",
        requestedBy: "Diajukan oleh",
        decidedBy: "Diputuskan oleh",
        affected: "Periode yang akan dibuka:",
        decisionNoteLabel: "Catatan keputusan (wajib)",
        approve: "Setujui & buka kembali",
        reject: "Tolak",
        cancel: "Batalkan permintaan",
        decisionNoteRequired: "Tuliskan catatan keputusan.",
        selfNotice: "Anda mengajukan permintaan ini; orang lain dengan izin persetujuan periode harus memutuskannya.",
      },
      range: {
        fromLabel: "Dari periode",
        toLabel: "Sampai periode",
        ytdButton: "Tahun berjalan (YTD)",
        singleButton: "Satu periode",
        rangeCaption: "Rentang laporan",
        priorUnclosed: "Laba / (rugi) tahun lalu belum ditutup",
        cashFlowTitle: "Arus kas (metode tidak langsung)",
        cashFlowNetIncome: "Laba / (rugi) bersih",
        cashFlowOperating: "Perubahan modal kerja & akun operasional",
        cashFlowOperatingTotal: "Arus kas bersih dari aktivitas operasi",
        cashFlowInvesting: "Arus kas bersih dari aktivitas investasi",
        cashFlowInvestingNote: "Belum ada akun investasi (aset tetap menyusul).",
        cashFlowFinancing: "Arus kas bersih dari aktivitas pendanaan",
        cashFlowNetChange: "Kenaikan / (penurunan) kas bersih",
        cashFlowOpening: "Kas awal",
        cashFlowClosing: "Kas akhir",
        cashFlowReconciled: "Arus kas cocok dengan perubahan saldo kas",
        cashFlowNotReconciled: "Arus kas TIDAK cocok dengan perubahan saldo kas",
        cashFlowNoLines: "Tidak ada perubahan pada rentang ini.",
      },
      periodLabel: "Periode pelaporan",
      refreshButton: "Segarkan",
      exportCsvButton: "Ekspor CSV neraca saldo",
      kpiTbBalanceLabel: "Total neraca saldo",
      kpiTbBalancedBadge: "Seimbang",
      kpiTbUnbalancedBadge: "Tidak seimbang",
      kpiNetIncomeLabel: "Laba / (rugi) bersih",
      kpiTotalAssetsLabel: "Total aset",
      kpiControlStatusLabel: "Akun kontrol",
      kpiAllReconciled: "5/5 cocok",
      kpiVariancesFound: "Ada selisih",
      tabReconciliationClose: "Rekonsiliasi & tutup periode",
      tabTrialBalance: "Neraca saldo",
      tabStatements: "Laba rugi & neraca",
      tabAgingSummary: "Umur piutang & utang",
      reconciliationsTitle: "Rekonsiliasi 5 akun kontrol",
      reconciliationsSubtitle:
        "Membandingkan saldo buku besar dengan catatan operasional (kas dan bank, piutang, persediaan, barang diterima belum ditagih, dan hutang).",
      colControlAccount: "Akun kontrol",
      colGlBalance: "Saldo buku besar",
      colSubledgerBalance: "Saldo subledger",
      colVariance: "Selisih",
      colOpenItems: "Item terbuka",
      colStatus: "Status",
      colDrilldown: "Penelusuran",
      drilldownButton: "Telusuri buku besar",
      periodCloseTitle: "Daftar periode akuntansi & kontrol tutup buku",
      periodCloseSubtitle:
        "Tutup periode untuk menghentikan posting baru, kunci permanen setelah tinjauan selesai, atau buka kembali periode CLOSED dengan alasan tertulis.",
      colPeriodCode: "Periode",
      colDateRange: "Rentang tanggal",
      colPeriodStatus: "Status",
      colCloseNote: "Catatan terakhir",
      colActions: "Tindakan",
      closePeriodButton: "Tutup periode",
      lockPeriodButton: "Kunci permanen",
      reopenPeriodButton: "Buka kembali",
      closeHistoryTitle: "Riwayat audit tutup buku periode",
      closeHistoryEmpty: "Belum ada catatan tutup buku atau pembukaan kembali pada perusahaan ini.",
      colReviewTime: "Waktu (WIB)",
      colReviewAction: "Aksi",
      colReviewTb: "Saldo neraca saldo",
      colReviewVariances: "Selisih kontrol",
      colReviewReason: "Catatan / alasan",
      tbTitle: "Neraca saldo",
      tbSubtitle: "Pilih akun untuk melihat jurnalnya.",
      colAccount: "Akun",
      colType: "Jenis",
      colOpeningDr: "Debit awal",
      colOpeningCr: "Kredit awal",
      colPeriodDr: "Debit periode",
      colPeriodCr: "Kredit periode",
      colEndingDr: "Debit akhir",
      colEndingCr: "Kredit akhir",
      tbTotalLabel: "Total neraca saldo",
      tbEmpty: "Belum ada akun buku besar aktif pada perusahaan ini.",
      pnlTitle: "Laporan laba rugi (profit & loss)",
      pnlRevenueHeading: "Pendapatan",
      pnlExpenseHeading: "Beban & HPP",
      pnlTotalRevenue: "Total pendapatan",
      pnlTotalExpense: "Total beban",
      pnlNetIncome: "Laba / (rugi) bersih",
      bsTitle: "Laporan posisi keuangan (neraca)",
      bsAssetHeading: "Aset",
      bsLiabilityHeading: "Liabilitas",
      bsEquityHeading: "Ekuitas",
      bsCurrentEarnings: "Laba / (rugi) tahun berjalan",
      bsTotalAssets: "Total aset",
      bsTotalLiabEquity: "Total liabilitas & ekuitas",
      bsBalancedBadge: "Neraca seimbang",
      bsUnbalancedBadge: "Selisih neraca",
      agingTitle: "Ringkasan umur hutang & piutang",
      agingSubtitle: "Distribusi saldo terbuka berdasarkan jatuh tempo per tanggal akhir periode aktif.",
      agingApHeading: "Umur hutang usaha",
      agingArHeading: "Umur piutang usaha",
      agingCurrent: "Belum jatuh tempo",
      aging1To30: "1–30 Hari",
      aging31To60: "31–60 Hari",
      aging61To90: "61–90 Hari",
      agingOver90: "> 90 Hari",
      agingTotalOpen: "Total terbuka",
      agingOpenCountSuffix: "dokumen terbuka",
      drilldownTitle: "Penelusuran buku besar akun",
      drilldownLoading: "Memuat mutasi jurnal akun...",
      drilldownEmpty: "Tidak ada baris jurnal terposting untuk akun ini pada periode terpilih.",
      drilldownCloseButton: "Tutup panel",
      colJournalNumber: "Nomor jurnal",
      colPostingDate: "Tanggal",
      colSource: "Modul / sumber",
      colDescription: "Keterangan",
      colDebit: "Debit",
      colCredit: "Kredit",
      colRunningBalance: "Saldo berjalan",
      drawerCloseTitle: "Tutup periode akuntansi",
      drawerLockTitle: "Kunci permanen periode akuntansi",
      drawerReopenTitle: "Buka kembali periode tertutup",
      drawerNoteLabel: "Catatan tutup buku (opsional)",
      drawerNotePlaceholder: "Contoh: Rekonsiliasi 5 akun kontrol selesai, siap tutup bulan.",
      drawerReasonLabel: "Alasan pembukaan kembali (wajib)",
      drawerReasonPlaceholder: "Contoh: Jurnal penyesuaian faktur akhir bulan sesuai persetujuan Controller.",
      drawerSubmitClose: "Konfirmasi tutup periode",
      drawerSubmitLock: "Konfirmasi kunci permanen",
      drawerSubmitReopen: "Ajukan buka kembali",
      drawerCancel: "Batal",
      drawerBusy: "Memproses...",
      successClosed: "Periode berhasil ditutup dan bukti pemeriksaan telah direkam.",
      successLocked: "Periode berhasil dikunci secara permanen (LOCKED).",
      successReopened: "Permintaan buka kembali tersimpan dan menunggu persetujuan orang lain.",
      statusLabels: {
        OPEN: "Terbuka",
        CLOSED: "Tertutup",
        LOCKED: "Terkunci permanen",
      },
      reconciliationStatusLabels: {
        RECONCILED: "Terekonsiliasi",
        VARIANCE: "Ada selisih",
        UNMAPPED: "Belum dipetakan",
      },
      actionTypeLabels: {
        CLOSED: "Ditutup",
        LOCKED: "Dikunci permanen",
        REOPENED: "Dibuka kembali",
      },
      accountTypeLabels: {
        ASSET: "Aset",
        LIABILITY: "Liabilitas",
        EQUITY: "Ekuitas",
        REVENUE: "Pendapatan",
        EXPENSE: "Beban",
      },
      kpiAriaLabel: "Ringkasan KPI akuntansi",
      sourceModuleLabels: {
        DEMO_SEED: "Saldo awal",
        MANUAL_GL: "Jurnal manual",
        GL_REVERSAL: "Pembalikan buku besar",
        GL_MANUAL: "Jurnal manual buku besar",
        INVENTORY: "Persediaan",
        PROCUREMENT: "Pengadaan",
        AP: "Hutang usaha",
        PAYABLES: "Hutang usaha",
        CASH: "Kas & bank",
        PAYMENTS: "Pembayaran & bank",
        FULFILLMENT: "Pengiriman",
        BILLING: "Penagihan",
        AR: "Piutang usaha",
        RECEIVABLES: "Piutang usaha",
      },
      sourceDocumentTypeLabels: {
        OPENING_SEED: "Saldo awal",
        MANUAL_JOURNAL: "Jurnal umum",
        JOURNAL_ENTRY: "Entri jurnal buku besar",
        JOURNAL_REVERSAL: "Jurnal pembalik",
        PURCHASE_ORDER: "Pesanan pembelian",
        GOODS_RECEIPT: "Penerimaan gudang (GRN)",
        VALUED_ACCEPTANCE: "Penerimaan bernilai",
        SUPPLIER_INVOICE: "Faktur pemasok",
        SUPPLIER_BILL: "Tagihan pemasok",
        SUPPLIER_RETURN: "Retur pemasok",
        SUPPLIER_CREDIT_NOTE: "Nota kredit pemasok",
        SUPPLIER_PAYMENT: "Pembayaran pemasok",
        BANK_PAYMENT_MATCH: "Rekonsiliasi pembayaran bank",
        BANK_PAYMENT_RECONCILIATION: "Rekonsiliasi bank",
        BANK_PAYMENT_REJECTION: "Penolakan bank",
        SALES_ORDER: "Pesanan penjualan",
        SALES_SHIPMENT: "Pengiriman penjualan",
        CUSTOMER_INVOICE: "Faktur pelanggan",
        CUSTOMER_CREDIT_NOTE: "Nota kredit pelanggan",
        CUSTOMER_RECEIPT: "Penerimaan pelanggan",
        CUSTOMER_RECEIPT_REVERSAL: "Pembalikan penerimaan",
        BUSINESS_DOCUMENT: "Dokumen bisnis",
        FINANCIAL_PERIOD: "Periode akuntansi",
        OUTBOX_MESSAGE: "Pesan outbox integrasi",
        BANK_STATEMENT: "Mutasi bank",
        PICK_ORDER: "Perintah pick gudang",
        STOCK_RESERVATION: "Reservasi stok",
        STOCK_MOVEMENT: "Pergerakan stok",
        RECEIPT_INSPECTION: "Inspeksi mutu penerimaan",
        ITEM: "Barang katalog",
        PARTNER: "Mitra bisnis",
        WAREHOUSE: "Gudang",
        TAX_CODE: "Kode pajak",
        GL_ACCOUNT: "Akun buku besar",
        APPROVAL_CASE: "Kasus persetujuan",
        INVITATION: "Undangan pengguna",
        ENTITY_ACCESS_GRANT: "Izin akses perusahaan",
        REPLACEMENT_AUTHORIZATION: "Otorisasi penggantian (RPA)",
        SUPPLIER_CREDIT: "Kredit pemasok (SCN)",
      },
      errors: {
        prior_period_not_closed: "Tutup periode sebelumnya terlebih dahulu.",
        dispatched_uninvoiced_unacknowledged: "Tinjau daftar pengiriman yang belum difakturkan sebelum menutup.",
        recognition_required: "Bukukan pengakuan yang jatuh tempo sebelum menutup periode.",
        reopen_request_pending: "Sudah ada permintaan buka kembali yang menunggu untuk periode ini.",
        later_period_locked: "Periode setelahnya terkunci permanen, jadi periode ini tidak dapat dibuka kembali.",
        four_eyes_violation: "Anda tidak boleh memutuskan permintaan Anda sendiri.",
        reopen_request_already_decided: "Permintaan ini sudah diputuskan. Muat ulang.",
        reopen_request_cancel_forbidden: "Hanya pengaju yang dapat membatalkan permintaan.",
        reopen_decision_invalid: "Tuliskan catatan keputusan.",
        period_not_closed: "Periode ini masih terbuka.",
        close_task_note_required: "Tuliskan catatan tinjauan.",
        period_soft_locked: "Periode dikunci untuk area ini; posting memerlukan izin pengecualian kunci.",
        step_up_required: "Verifikasi ulang identitas Anda, lalu ulangi aksi ini.",
        fiscal_year_closed: "Tahun buku sudah ditutup; buka kembali tahun bukunya, bukan periodenya.",
        invalid_report_range: "Rentang laporan harus dalam satu tahun buku, dan periode awal tidak boleh setelah periode akhir.",
        period_balance_projection_mismatch: "Saldo periode tidak cocok dengan baris jurnal; penutupan diblokir. Hubungi administrator.",
        period_close_control_variance:
          "Penutupan periode diblokir karena masih terdapat selisih pada akun kontrol GL.",
        period_not_open: "Periode tidak dalam status OPEN sehingga tidak dapat ditutup.",
        period_must_be_closed_before_lock:
          "Periode harus berstatus CLOSED terlebih dahulu sebelum dikunci permanen.",
        period_locked_reopen_blocked:
          "Periode terkunci bersifat permanen dan tidak dapat dibuka kembali sampai kebijakannya disetujui.",
        period_reopen_reason_required:
          "Alasan tertulis wajib diisi untuk membuka kembali periode yang sudah ditutup.",
        insufficient_entity_permission:
          "Izin entitas aktif Anda tidak mencukupi untuk menjalankan aksi periode ini.",
      },
    },
    documents: {
      heading: "Dokumen bisnis, jejak bukti & operasional",
      lead: "Unggah dan tautkan bukti transaksi dengan verifikasi integritas, unduhan bertanda tangan, ringkasan PDF, antrean pengecualian, diagnostik outbox, dan jejak audit perusahaan.",
      backToEntity: "Kembali ke ringkasan perusahaan",
      readOnlyNotice:
        "Mode baca saja pada entitas aktif: Anda dapat meninjau dokumen, mengunduh dengan token bertanda tangan, dan mengekspor CSV audit, namun unggah bukti dan coba ulang outbox memerlukan izin tulis.",
      governanceTitle: "Kebijakan retensi & berbagi dokumen (menunggu persetujuan)",
      governanceBody:
        "Semua dokumen bisnis dan tautan bukti bersifat permanen dan tidak pernah dapat mengubah fakta keuangan yang telah diposting. Tidak ada URL publik; setiap unduhan divalidasi dengan sesi aktif dan token bertanda tangan berbatas waktu.",
      kpiAriaLabel: "Ringkasan KPI dokumen dan operasional",
      kpiTotalDocs: "Dokumen & bukti tertaut",
      kpiExceptions: "Antrean pengecualian aktif",
      kpiAuditEvents: "Rekam jejak audit perusahaan",
      kpiOutboxStatus: "Outbox integrasi (gagal / antre)",
      kpiNoExceptions: "Tidak ada pengecualian",
      kpiExceptionsActive: "Perlu tinjauan",
      kpiOutboxHealthy: "Sehat",
      kpiOutboxFailedSuffix: "gagal",
      uploadOpenButton: "Unggah & tautkan bukti",
      exportAuditCsvButton: "Ekspor CSV audit",
      refreshButton: "Segarkan",
      searchPlaceholder: "Cari nomor dokumen, berkas, referensi, atau audit...",
      filterCategoryAll: "Semua kategori",
      tabDocuments: "Dokumen & bukti",
      tabExceptionsOutbox: "Pengecualian & outbox",
      tabAudit: "Jejak audit perusahaan",
      drawerTitle: "Unggah dokumen & tautkan ke transaksi sumber",
      drawerFileLabel: "Pilih berkas (PDF, PNG, JPEG, CSV, TXT · maks 5 MB)",
      drawerCategoryLabel: "Kategori bukti",
      drawerSourceModuleLabel: "Modul sumber",
      drawerSourceTypeLabel: "Jenis dokumen sumber",
      drawerSourceNumberLabel: "Nomor dokumen sumber",
      drawerSourceNumberPlaceholder: "Contoh: PO-2026-00001 atau INV-2026-00001",
      drawerSourceIdLabel: "ID referensi sumber",
      drawerSourceIdPlaceholder: "Contoh: PO-2026-00001",
      drawerNotesLabel: "Catatan bukti (opsional)",
      drawerNotesPlaceholder: "Contoh: Faktur Pajak tervalidasi untuk penagihan Q4.",
      drawerSubmit: "Simpan & tautkan bukti",
      drawerBusy: "Mengunggah...",
      drawerCancel: "Batal",
      docsTitle: "Daftar dokumen bisnis & bukti tertaut",
      docsEmpty: "Belum ada dokumen bukti yang ditautkan pada perusahaan ini.",
      colDocNumber: "Nomor dokumen",
      colFile: "Berkas",
      colCategory: "Kategori",
      colSourceRef: "Referensi sumber",
      colIntegrity: "Integritas (SHA-256)",
      colUploadedAt: "Diunggah (WIB)",
      colActions: "Tindakan",
      downloadButton: "Unduh aman",
      pdfSummaryButton: "Ringkasan PDF",
      exceptionsTitle: "Antrean pengecualian operasional",
      exceptionsEmpty: "Tidak ada pengecualian operasional terbuka pada perusahaan ini.",
      outboxTitle: "Diagnostik outbox integrasi",
      outboxEmpty: "Belum ada pesan outbox pada perusahaan ini.",
      colTopic: "Topik",
      colStatus: "Status",
      colAttempts: "Percobaan",
      colLastError: "Kesalahan terakhir",
      colCreatedAt: "Dibuat (WIB)",
      retryButton: "Coba ulang",
      auditTitle: "Jejak audit perusahaan (permanen)",
      auditEmpty: "Belum ada catatan audit yang cocok dengan filter.",
      colEventType: "Peristiwa",
      colSubject: "Subjek",
      colSummary: "Ringkasan",
      colTime: "Waktu (WIB)",
      successUploaded: "Dokumen bukti berhasil diunggah, terverifikasi integritasnya, dan ditautkan.",
      successRetried: "Pesan outbox gagal berhasil dimasukkan kembali ke antrean (PENDING).",
      categoryLabels: {
        TAX_EVIDENCE: "Bukti pajak",
        DELIVERY_PROOF: "Bukti kirim (POD)",
        SUPPLIER_INVOICE: "Faktur pemasok",
        BANK_ADVICE: "Bukti transfer bank",
        CONTRACT: "Kontrak komersial",
        GENERAL: "Dokumen umum",
      },
      severityLabels: {
        HIGH: "Tinggi",
        MEDIUM: "Sedang",
        LOW: "Rendah",
      },
      outboxStatusLabels: {
        PENDING: "Menunggu",
        PROCESSED: "Terkirim",
        FAILED: "Gagal",
      },
      errors: {
        unsafe_file_content: "Konten berkas ditolak oleh pemeriksaan keamanan (terdeteksi biner/skrip berbahaya).",
        unsupported_media_type: "Jenis berkas tidak diizinkan. Gunakan PDF, PNG, JPEG, CSV, atau TXT.",
        file_too_large: "Ukuran berkas melebihi batas maksimum 5 MB.",
        insufficient_entity_permission: "Izin perusahaan aktif Anda tidak mencukupi untuk aksi dokumen ini.",
      },
    },
  },
  "en-US": {
    appName: "Orphac Athera",
    envLabel: "Business workspace",
    localeLabel: "Language",
    profile: {
      title: "Account profile",
      identity: "Account details",
      language: "Display language",
      languageScope: "This setting applies to Athera in this browser.",
      switchLanguage: "Switch to {language}?",
      applyLanguage: "Change language",
      theme: "Appearance",
      themeScope: "This setting applies to Athera in this browser.",
      switchTheme: "Switch to {theme}?",
      applyTheme: "Change appearance",
      themeLight: "Light",
      themeDark: "Dark",
      cancel: "Cancel",
      signOutTitle: "Sign out of Athera?",
      signOutBody: "You’ll need to sign in again to open your workspace.",
    },
    notFound: {
      title: "Page not found",
      body: "The page you requested is unavailable. Check the address or return to the home page.",
      home: "Go to home page",
    },
    login: {
      heading: "Sign in to operations",
      subtitle: "Sign in with your organization account.",
      emailLabel: "Work email",
      emailPlaceholder: "name@company.co.id",
      passwordLabel: "Password",
      rememberLabel: "Stay signed in after closing this browser (up to 12 hours; sign out after 30 minutes of inactivity)",
      submitIdle: "Sign in to Athera",
      submitBusy: "Verifying credentials...",
      showPassword: "Show password",
      hidePassword: "Hide password",
      mfaChallengeBody: "Enter the 6-digit code from your authenticator app to finish signing in.",
      mfaCodeLabel: "One-time code",
      mfaCodePlaceholder: "123456",
      mfaMethodTotp: "Authenticator code",
      mfaMethodRecovery: "Recovery code",
      mfaRecoveryLabel: "Recovery code",
      mfaRecoveryPlaceholder: "XXXXX-XXXXX",
      mfaSubmitIdle: "Verify and sign in",
      mfaSubmitBusy: "Verifying code...",
      mfaBackToPassword: "Back to password",
      securityNoteTitle: "Account access",
      securityPoints: [
        "Use your organization account to sign in.",
        "Sign out when you finish on a shared device.",
        "You can open only workspaces your administrator has assigned to you.",
      ],
      demoHintTitle: "Demo account",
      demoHintBody: "Use your demo email and password to explore the sample workspace.",
      errors: {
        invalid_credentials: "The email or password is incorrect, or sign-in is temporarily paused after repeated attempts. Wait a few minutes and try again.",
        login_rate_limited: "Too many sign-in attempts. Wait a minute and try again.",
        account_locked: "Account temporarily locked due to repeated failed attempts. Wait and retry.",
        account_inactive: "This account is inactive. Contact your organization administrator.",
        csrf_validation_failed: "This form expired for security reasons. Try signing in again.",
        validation_error: "Enter both email and password before signing in.",
        mfa_challenge_required: "MFA verification required. Enter the 6-digit code from your authenticator app.",
        mfa_challenge_invalid: "That code is invalid or has expired. Sign in again.",
        mfa_code_required: "Enter the 6-digit code from your authenticator app.",
        session_conflict: "An active session already exists. Sign out before signing in again.",
        step_up_required: "This action requires a fresh identity verification.",
        upstream_unavailable: "Athera is unavailable. Try again shortly.",
        unknown: "Unable to sign in right now. Please try again.",
      },
    },
    shell: {
      skipToMain: "Skip to main content",
      scopeUnboundBadge: "No active workspace",
      scopeCompactBadge: "No active company scope",
      scopeUnboundHint: "Contact an Organization Administrator to assign a tenant and company grants.",
      scopeBoundHint: "Tenant and legal-company scope is enforced on every request according to your access.",
      selectScope: "Select company",
      switchScopeLabel: "Switch legal-company workspace",
      scopeMenuHeading: "Authorized legal companies",
      openDirectoryLink: "Open workspace directory",
      activeTag: "Active",
      signOut: "Sign out",
      signingOut: "Signing out...",
      logoutError: "Failed to sign out cleanly. Try again.",
      navTitle: "Operational modules",
      openMenu: "Open navigation menu",
      closeMenu: "Close navigation menu",
      navItems: {
        overview: "Overview",
        workspaces: "Companies",
        invitations: "Invitations",
        partners: "Partners",
        catalog: "Items & units",
        approvals: "Approvals",
        procurement: "Purchase orders",
        receiving: "Receiving",
        returns: "Supplier returns",
        inventory: "Inventory",
        payables: "Supplier bills",
        payments: "Payments & bank",
        sales: "Sales",
        fulfillment: "Picking & dispatch",
        billing: "Customer invoices",
        receivables: "Customer payments",
        finance: "Ledger",
        reports: "Reports & close",
        documents: "Documents",
        admin: "Administration",
      },
      lockedSuffix: "Not granted in active company",
      permittedSuffix: "Permitted; not yet available",
      navGroups: {
        purchasing: "Purchasing",
        sales: "Sales",
        finance: "Finance",
      },
      collapseNav: "Collapse sidebar",
      expandNav: "Expand sidebar",
      breadcrumbLabel: "Breadcrumb",
      modulePlannedHint: "Planned",
      sessionHeading: "Session identity & authorization summary",
      sessionLead: "Your account and active workspace assignments.",
      recordCardTitle: "Account identity record",
      fieldUser: "Display name",
      fieldEmail: "Registered email",
      fieldLocale: "Preferred locale",
      fieldLastLogin: "Last signed in (WIB)",
      fieldWorkspaceStatus: "Workspace status",
      workspaceAccessActive: "Active",
      fieldAuthorizedCount: "Authorized companies",
      fieldMfaStatus: "TOTP MFA protection",
      boundaryTitle: "Your access boundary",
      boundaryBody:
        "Every workspace request is checked against your memberships and entity grants; data outside your access can neither be read nor changed.",
      nextStepHeading: "Legal-company workspaces",
      nextStepBodyActive:
        "Open the workspace directory to enter an authorized legal entity or switch entities cleanly without stale cache.",
      nextStepBodyEmpty:
        "No active tenant membership or entity grants are assigned. Accept an invitation token or contact an admin.",
      openDirectoryCta: "Open workspace directory",
      loadingSession: "Checking active session...",
      errorHeading: "Unable to verify session",
      errorRetry: "Retry",
      errorBackToLogin: "Back to sign in",
      search: {
        trigger: "Search pages or companies…",
        label: "Search or jump to",
        tooltip: "Search (⌘K)",
        groupPages: "Pages",
        groupEntities: "Companies",
        empty: "No results.",
        hints: "↑↓ select · ↵ open · esc close",
      },
      entityMenuHeading: "Companies",
      settings: "Settings",
    },
    stepUp: {
      title: "Re-authentication required",
      description: "The action you attempted requires fresh identity proof on this session.",
      passwordTab: "Password",
      totpTab: "TOTP code",
      passkeyTab: "Passkey",
      passkeyHint: "Use a passkey registered on this account to verify.",
      passwordLabel: "Account password",
      codeLabel: "6-Digit authenticator code",
      codePlaceholder: "123456",
      submitIdle: "Verify",
      submitBusy: "Verifying...",
      cancel: "Cancel",
      close: "Close",
      successBody: "Verification succeeded; this session is elevated for a few minutes.",
      retryHint: "Retry your original action to continue.",
      errors: {
        step_up_failed: "The proof could not be verified. Check it and try again.",
        invalid_step_up_request: "Choose one method and complete the required proof.",
        unauthenticated: "Session expired. Sign in again to continue.",
        unknown: "Verification could not be processed. Try again shortly.",
      },
    },
    mfa: {
      cardTitle: "TOTP MFA security (elevated approvals)",
      enabledBadge: "MFA active",
      disabledBadge: "MFA not enabled",
      description: "Required before deciding approval cases under high-risk privilege escalation policy.",
      setupButton: "Generate TOTP secret",
      setupBusy: "Generating secret...",
      sharedKeyLabel: "Authenticator shared secret (Base32)",
      codeLabel: "6-Digit authenticator code",
      codePlaceholder: "123456",
      verifyButton: "Verify & enable MFA",
      verifyBusy: "Verifying...",
      verifiedNotice: "TOTP MFA is enabled on your account.",
      codeRequiredError: "Enter the 6-digit code from your authenticator app.",
    },
    invitations: {
      heading: "Accept organization invitation",
      lead: "Redeem a single-use invitation token issued by your Organization Administrator for this email.",
      cardTitle: "Legal-company access activation",
      tokenLabel: "Invitation token",
      tokenPlaceholder: "Paste invitation token here",
      submitButton: "Accept invitation & activate scope",
      submitBusy: "Validating token...",
      successTitle: "Invitation accepted",
      successBody: "Your tenant membership and invited company role grants are active without restoring any prior revoked grants.",
      enterGrantedEntity: "Open granted company",
      tokenRequiredError: "Enter the single-use invitation token provided by your administrator.",
      errors: {
        invitation_not_found: "Invitation token was not found.",
        invitation_expired: "This invitation has expired. Ask an administrator for a new token.",
        invitation_revoked: "This invitation was revoked by an administrator.",
        invitation_already_accepted: "This invitation token has already been redeemed.",
        invitation_email_mismatch: "Your signed-in email does not match the invited recipient.",
      },
    },
    workspaces: {
      heading: "Workspace directory",
      lead: "Only tenants and legal companies with active membership and grants for your account are listed.",
      tenantCountLabel: "Active tenants",
      entityCountLabel: "Authorized companies",
      colCode: "Company code",
      colName: "Legal company name",
      colEntity: "Legal company",
      colNpwp: "Tax ID (NPWP)",
      colFiscal: "Currency & time zone",
      colFiscalProfile: "Tax ID & fiscal context",
      colGrants: "Active grants",
      colAction: "Action",
      enterWorkspace: "Enter workspace",
      activeStatus: "Active",
      noNpwp: "Not registered",
      emptyTitle: "No authorized workspaces assigned",
      emptyBody:
        "Your account is verified, but you hold no active tenant memberships or legal-entity access grants. Access remains denied by default.",
      emptyIdentityRef: "Authenticated identity reference",
      emptyGuidanceTitle: "Provisioning workspace access",
      emptyGuidanceStep1: "Ask an Organization Administrator to issue an company invitation token for your account email.",
      emptyGuidanceStep2: "Once received, open Accept Invitation to activate scoped company access.",
      openInvitationCta: "Redeem invitation token",
      devConsoleCta: "Development console",
    },
    entitySheet: {
      backToDirectory: "Workspace directory",
      contextCardTitle: "Legal company profile & fiscal context",
      fieldTenant: "Parent tenant",
      fieldEntityCode: "Company code",
      fieldEntityName: "Registered name",
      fieldNpwp: "Tax ID (NPWP)",
      fieldCurrency: "Company currency",
      fieldCountryTz: "Jurisdiction & time zone",
      fieldEvaluatedAt: "Evaluated at (WIB)",
      permissionsCardTitle: "Effective permissions & module readiness",
      colModule: "Operational module",
      colPermission: "Permission code",
      colReadiness: "Readiness state",
      availableState: "Available",
      permittedPlannedState: "Not yet available",
      notGrantedState: "No access",
      loadingEntity: "Loading isolated company workspace...",
      unavailableTitle: "Workspace scope unavailable",
      unavailableBody:
        "The requested tenant or legal entity does not exist or is outside your active authorization.",
      forbiddenTitle: "Insufficient company permission",
      forbiddenBody:
        "You can access this legal entity, but your active grants do not include the required permission.",
      returnWorkspaces: "Return to workspace directory",
      moduleNames: {
        overview: "Company overview & governance",
        partners: "Business partners (suppliers & customers)",
        catalog: "Item catalogue & unit conversions",
        approvals: "Approval inbox",
        procurement: "Purchase orders, receiving & suppliers",
        receiving: "Dock receiving (unvalued)",
        returns: "Supplier returns & credit notes (SRN / RPA / SCN)",
        inventory: "Inventory & stock ledger",
        payables: "Accounts payable, 3-Way match & price diff",
        payments: "Supplier payments, outbound clearing & bank reconciliation",
        sales: "Sales & invoicing",
        fulfillment: "Sales reservation, pick & dispatch fulfillment",
        billing: "Customer billing, output tax & accounts receivable",
        receivables: "Customer receipts, allocation & AR aging",
        finance: "Finance, indonesian tax & ledger",
        reports: "Financial statements, control reconciliations & period close",
        documents: "Business documents, exception queue & audit trails",
        admin: "Organization administration & audit",
      },
    },
    approvals: {
      heading: "Approval inbox",
      lead: "Submit scoped company grant requests or review pending cases independently. The requester cannot approve their own submission.",
      requestCardTitle: "Submit company permission request",
      policyLabel: "Approval policy",
      policyLabels: {
        SENSITIVE_ACCESS_CHANGE: "Sensitive access change",
        HIGH_RISK_PRIVILEGE_ESCALATION: "High-risk privilege escalation (MFA)",
        PURCHASE_ORDER_COMMITMENT: "Purchase order commitment",
        SUPPLIER_BILL_POSTING: "Supplier bill posting",
        SUPPLIER_RETURN_AUTHORIZATION: "Supplier return authorization",
      },
      permissionLabel: "Requested permission",
      reasonLabel: "Business justification",
      reasonPlaceholder: "e.g., Needed for Q4 stock audit",
      submitButton: "Submit approval request",
      submitBusy: "Submitting request...",
      casesCardTitle: "Company approval cases",
      emptyCases: "No approval cases recorded for this legal company yet.",
      colCase: "Request & policy",
      colRequester: "Requester & decider",
      colPolicy: "Policy",
      colStatus: "Status",
      colDecisionAction: "Independent decision",
      statusPending: "Pending decision",
      statusApproved: "Approved",
      statusRejected: "Rejected",
      selfApprovalNotice: "Independent approval rule: you are the requester or beneficiary of this case; only another authorized approver can decide it.",
      mfaRequiredTag: "MFA required",
      reasonRequiredError: "Enter a business justification before submitting this request.",
      decisionReasonPlaceholder: "Written approval or rejection reason...",
      decisionReasonRequired: "Enter a written reason before approving or rejecting.",
      mfaEnrollPrompt: "This policy requires TOTP MFA enrollment before you can decide requests.",
      mfaEnrollLink: "Enable MFA on account home",
      decidedPrefix: "Decided",
      approveButton: "Approve",
      rejectButton: "Reject",
      decidingBusy: "Deciding...",
      errors: {
        four_eyes_self_approval_forbidden: "You cannot decide your own request; a second approver is required.",
        mfa_required: "This policy requires TOTP MFA enrollment before deciding.",
        case_already_decided: "This approval case has already been decided.",
      },
    },
    admin: {
      heading: "Company administration, invitations & audit",
      lead: "Manage tenant memberships, single-use company invitations, grants, the audit trail, and outbox processing.",
      outboxCardTitle: "Tenant transactional outbox status",
      outboxPending: "Pending",
      outboxProcessed: "Processed",
      outboxFailed: "Failed",
      dispatchOutboxButton: "Process outbox queue",
      dispatchBusy: "Dispatching...",
      membersCardTitle: "Tenant members & company grants",
      colMember: "Member & MFA",
      colMembershipState: "Membership status",
      colGrants: "Active company grants",
      colMemberActions: "Administration actions",
      addPermissionLabel: "Add grant",
      grantButton: "Grant",
      suspendButton: "Suspend",
      revokeButton: "Revoke access",
      mfaActiveTag: "MFA active",
      mfaOffTag: "No MFA",
      selfLockedHint: "Current actor",
      statusLabels: {
        ACTIVE: "Active",
        SUSPENDED: "Suspended",
        REVOKED: "Revoked",
        PENDING: "Pending",
        ACCEPTED: "Accepted",
        EXPIRED: "Expired",
      },
      inviteCardTitle: "Invite user to this company",
      inviteEmailLabel: "Recipient email",
      inviteEmailPlaceholder: "staff@demo.athera.local",
      inviteEmailRequiredError: "Enter a valid recipient email address.",
      inviteRoleLabel: "Role template",
      inviteExpiryLabel: "Expiry (hours)",
      createInviteButton: "Create invitation",
      createInviteBusy: "Issuing invitation...",
      tokenCreatedTitle: "One-time invitation token issued",
      tokenCreatedNote: "Copy this token or link now; the server stores only a fingerprint of the token, not the token itself:",
      copyTokenButton: "Copy token",
      copiedTokenLabel: "Copied",
      openRedeemLink: "Open invitation redemption page",
      revokeInviteButton: "Revoke invitation",
      colInviteEmail: "Invited email",
      colInviteRole: "Role template",
      colInviteStatus: "Status",
      colInviteExpiry: "Expires (WIB)",
      colInviteAction: "Action",
      auditCardTitle: "Company audit trail",
      colAuditTime: "Time (WIB)",
      colAuditEvent: "Event",
      colAuditActor: "Actor",
      colAuditSummary: "Summary",
      emptyAudit: "No audit events recorded yet.",
      errors: {
        invalid_permission_code: "Permission code is not in the approved catalog.",
        grant_already_exists: "Member already holds this active permission.",
      },
    },
    partners: {
      heading: "Business partners (suppliers & customers)",
      lead: "Tenant-shared partner masters with per-legal-company operational eligibility and metadata-only tax registration.",
      backToEntity: "Company summary",
      readOnlyNotice: "Read-only mode: you can view partner records but do not have edit rights.",
      od07MetadataNotice: "Note: NPWP and PKP status are stored strictly as master metadata; statutory Indonesian PPN/PPh rate determination applies in the tax module.",
      filterCardTitle: "Search & filter partners",
      searchLabel: "Search code / name",
      searchPlaceholder: "e.g., PT-DUAL-01 or mitra niaga",
      roleFilterLabel: "Partner role",
      roleFilterAll: "All roles",
      roleFilterSupplier: "Suppliers",
      roleFilterCustomer: "Customers",
      statusFilterLabel: "Status",
      statusFilterAll: "All statuses",
      eligibleOnlyLabel: "Eligible in active company only",
      createCardTitle: "Add business partner",
      codeLabel: "Partner code",
      codePlaceholder: "PT-DAGANG-01",
      legalNameLabel: "Legal company name",
      legalNamePlaceholder: "PT dagang serba usaha nusantara",
      displayNameLabel: "Display name",
      displayNamePlaceholder: "Dagang serba usaha",
      rolesLabel: "Commercial roles",
      roleSupplierCheck: "Supplier (purchasing & AP)",
      roleCustomerCheck: "Customer (sales & AR)",
      npwpLabel: "Tax ID / NPWP (optional)",
      npwpPlaceholder: "01.333.444.5-011.000",
      pkpLabel: "PKP metadata",
      scopeModeLabel: "Company scope",
      createButton: "Save new partner",
      createBusy: "Saving partner...",
      listCardTitle: "Tenant business partners",
      emptyList: "No partners match the current filter criteria.",
      colCodeName: "Code & partner name",
      colRoles: "Roles",
      colScopeTax: "Scope & PKP metadata",
      colEligibility: "Active company eligibility",
      colStatusAction: "Status & actions",
      inspectButton: "Inspect & configure",
      viewDetailsButton: "View details",
      roleBothBadge: "Supplier & customer",
      roleSupplierBadge: "Supplier",
      roleCustomerBadge: "Customer",
      supplierEligibleTag: "Purchasing eligible",
      customerEligibleTag: "Sales eligible",
      ineligibleTag: "Ineligible here",
      detailCardTitle: "Partner detail, contacts & company eligibility",
      deactivateButton: "Deactivate partner",
      activateButton: "Reactivate partner",
      scopeAllOption: "All active companies",
      scopeRestrictedOption: "Restricted companies only",
      updateScopeLabel: "Company scope policy",
      updateScopeButton: "Apply scope mode",
      contactsTitle: "Registered contacts",
      emptyContacts: "No contacts recorded for this partner yet.",
      contactNameLabel: "Contact name",
      contactNamePlaceholder: "Dian permata",
      contactRoleLabel: "Contact role",
      contactEmailLabel: "Contact email",
      contactEmailPlaceholder: "dian@partner.co.id",
      contactPhoneLabel: "Phone",
      contactPhonePlaceholder: "+62-21-555-0199",
      contactPrimaryLabel: "Primary contact",
      addContactButton: "Add contact",
      addContactBusy: "Adding contact...",
      profileTitle: "Current legal-company eligibility profile",
      profileSupplierCheck: "Allow as supplier in this company",
      profileCustomerCheck: "Allow as customer in this company",
      profileTermsLabel: "Payment terms (days)",
      profileNotesLabel: "Company policy notes",
      profileNotesPlaceholder: "e.g., approved vendor for Jakarta hub",
      saveProfileButton: "Save company profile",
      saveProfileBusy: "Saving profile...",
      statusLabels: {
        ACTIVE: "Active",
        INACTIVE: "Inactive",
      },
      scopeLabels: {
        ALL_ENTITIES: "All companies",
        RESTRICTED_ENTITIES: "Restricted companies",
      },
      pkpLabels: {
        UNKNOWN: "Unknown",
        PKP: "PKP (metadata)",
        NON_PKP: "Non-PKP",
      },
      contactRoleLabels: {
        COMMERCIAL: "Commercial / sales",
        BILLING: "Billing / tax",
        RECEIVING_DISPATCH: "Receiving / dispatch",
      },
      validation: {
        codeRequired: "Enter a partner code (2–32 uppercase characters).",
        legalNameRequired: "Enter the partner legal name.",
        roleRequired: "Select at least one role: Supplier or Customer.",
        contactNameRequired: "Enter a contact name before submitting.",
        profileTermsInvalid: "Payment terms must be an integer between 0 and 365 days.",
      },
      errors: {
        duplicate_partner_code: "Partner code already exists in this tenant.",
        partner_role_incompatible: "Company eligibility cannot enable a role not assigned to this partner.",
        concurrency_conflict: "Partner was modified by another session. Reload before saving.",
        insufficient_entity_permission: "You do not have permission to manage partner records in this company.",
      },
    },
    catalog: {
      heading: "Item catalogue & units of measure",
      lead: "Maintain tenant units of measure, stock-free item definitions, exact decimal conversions, and per-company purchase/sales policies.",
      backToEntity: "Company summary",
      readOnlyNotice: "Read-only mode: you can view the catalog but do not have edit rights.",
      uomCardTitle: "Unit of measure dictionary",
      uomCodeLabel: "unit code",
      uomCodePlaceholder: "CTN",
      uomNameLabel: "Unit name",
      uomNamePlaceholder: "Master carton",
      uomScaleLabel: "Decimal scale",
      createUomButton: "Add unit",
      createUomBusy: "Saving unit...",
      scaleDiscreteHint: "0 = discrete integer units (e.g. PCS); 1–6 = continuous decimals (e.g. KG)",
      createItemCardTitle: "Add catalogue item",
      itemCodeLabel: "Item code",
      itemCodePlaceholder: "ITM-CTN-01",
      itemNameLabel: "Item / service name",
      itemNamePlaceholder: "Corrugated shipping carton 60x40x40 cm",
      itemKindLabel: "Item kind",
      baseUomLabel: "Base unit",
      purchaseUomLabel: "Default purchase unit",
      salesUomLabel: "Default sales unit",
      scopeModeLabel: "Company scope",
      createItemButton: "Save catalogue item",
      createItemBusy: "Saving item...",
      filterCardTitle: "Search & filter catalogue",
      searchLabel: "Search code / item name",
      searchPlaceholder: "e.g., ITM-PKG-001 or carton",
      kindFilterLabel: "Item kind",
      kindFilterAll: "All kinds",
      statusFilterLabel: "Status",
      statusFilterAll: "All statuses",
      eligibleOnlyLabel: "Eligible in active company only",
      listCardTitle: "Tenant item catalogue",
      emptyList: "No catalogue items match the current filter criteria.",
      colItem: "Code & item name",
      colKind: "Kind",
      colUoms: "Base · purchase · sales",
      colEligibility: "Active company policy",
      colAction: "Status & actions",
      inspectButton: "Configure unit & policy",
      viewItemButton: "View unit & policy",
      purchaseEligibleTag: "Purchase allowed",
      salesEligibleTag: "Sales allowed",
      ineligibleTag: "Blocked here",
      detailCardTitle: "Exact unit conversions & company policy",
      deactivateButton: "Deactivate item",
      activateButton: "Reactivate item",
      toggleScopeButton: "Apply scope mode",
      conversionsTitle: "Unit conversions to base unit",
      baseImplicitNote: "Base unit implicitly converts with factor 1.",
      emptyConversions: "No extra unit conversions configured yet (base 1:1 only).",
      convUomLabel: "Source unit",
      convFactorLabel: "Factor to base unit",
      convFactorPlaceholder: "24",
      addConvButton: "Save conversion",
      addConvBusy: "Saving...",
      converterTitle: "Verify exact decimal conversion",
      converterUomLabel: "From unit",
      converterQtyLabel: "Source quantity",
      converterQtyPlaceholder: "3",
      convertButton: "Convert to base unit",
      convertBusy: "Converting...",
      convertResultLabel: "Exact base quantity",
      convertRoundTripLabel: "Round-trip check",
      policyTitle: "Current legal-company eligibility policy",
      policyPurchaseCheck: "Allow purchase orders in this company",
      policySalesCheck: "Allow sales in this company",
      policyNotesLabel: "Policy notes",
      policyNotesPlaceholder: "e.g., active for Jakarta warehouse",
      savePolicyButton: "Save company policy",
      savePolicyBusy: "Saving policy...",
      statusLabels: {
        ACTIVE: "Active",
        INACTIVE: "Inactive",
      },
      kindLabels: {
        STOCKED_GOOD: "Stocked good",
        NON_STOCK_SERVICE: "Non-stock service",
      },
      lotPolicyLabel: "Lot / batch tracking policy",
      lotPolicyLabels: {
        NONE: "No lot tracking",
        OPTIONAL: "Optional lot",
        REQUIRED: "Required lot",
      },
      updateLotPolicyButton: "Apply lot policy",
      costingMethodLabel: "Inventory costing method",
      costingMovingAverage: "Moving average",
      costingFifo: "FIFO",
      costingStandard: "Standard cost",
      costingMethodLocked: "Locked since the first valued movement",
      applyCostingMethod: "Save method",
      scopeLabels: {
        ALL_ENTITIES: "All companies",
        RESTRICTED_ENTITIES: "Restricted companies",
      },
      validation: {
        uomCodeRequired: "Enter a unit code (1–16 characters).",
        uomNameRequired: "Enter the unit name.",
        itemCodeRequired: "Enter an item code (2–32 characters).",
        itemNameRequired: "Enter the item name.",
        factorInvalid: "Conversion factor must be strictly positive.",
        quantityInvalid: "Enter a positive numeric quantity.",
      },
      errors: {
        duplicate_uom_code: "Unit of measure code already exists in this tenant.",
        duplicate_item_code: "Item code already exists in this tenant.",
        base_uom_conversion_not_needed: "Base unit already has implicit factor 1.",
        fractional_discrete_base_quantity: "Conversion produces a fractional quantity for a discrete scale-0 base unit.",
        unsupported_uom_conversion: "No active conversion is registered between this item and unit.",
        concurrency_conflict: "Item was modified by another session. Reload before saving.",
        insufficient_entity_permission: "You do not have permission to manage catalog items in this company.",
        unlotted_stock_prevents_required_lot_policy:
          "Existing unlotted stock prevents switching this item to required lot tracking.",
        non_stock_item_cannot_enable_lot_tracking: "Non-stock service items cannot enable lot tracking.",
      },
    },
    finance: {
      heading: "Financial configuration & general ledger",
      lead: "Company chart of accounts, fiscal periods, subledger account mappings, effective-dated tax codes, and balanced journal entries.",
      backToEntity: "Company overview",
      readOnlyNotice: "Read-only mode: you can view financial data but cannot change configuration or post journals.",
      governanceNotice: "Tax and period policy notice: tax rules are unreviewed configurable templates, and statutory numbering and calendar policies await review with the tax advisor.",
      errorBlockedAccount: "Account: {account}.",
      tabJournals: "Journals & ledger",
      tabCoaMappings: "Chart of accounts & mappings",
      tabPeriodsTax: "Periods & tax rules",
      composerTitle: "Submit balanced journal",
      draftBadge: "Draft — unposted",
      postingDateLabel: "Posting date",
      sourceKeyLabel: "Source key",
      sourceKeyPlaceholder: "manual:jrn-2026-11-01",
      memoLabel: "Journal description",
      memoPlaceholder: "Jakarta office operating expense",
      lineAccountLabel: "Posting account",
      lineDescLabel: "Line memo",
      lineDescPlaceholder: "Line detail",
      lineDebitLabel: "Debit (IDR)",
      lineCreditLabel: "Credit (IDR)",
      addLineButton: "Add line",
      removeLineLabel: "Remove line",
      totalDebitLabel: "Total debit",
      totalCreditLabel: "Total credit",
      deltaLabel: "Variance",
      balancedTag: "Balanced (ready)",
      unbalancedTag: "Unbalanced",
      postJournalButton: "Commit balanced journal",
      postJournalBusy: "Submitting journal...",
      ledgerTitle: "Posted ledger entries",
      searchPlaceholder: "Search journal number, description, or source key",
      periodFilterAll: "All periods",
      kindFilterAll: "All entry kinds",
      emptyJournals: "No journal entries match the active filters.",
      colJournalNumber: "Number & kind",
      colDatePeriod: "Date & period",
      colDescriptionSource: "Description & source",
      colDebitCredit: "Debit / credit (IDR)",
      colStateAction: "Status & inspect",
      linesUnitLabel: "lines",
      postedBadge: "Posted",
      reversedBadge: "Reversed",
      reversalEntryBadge: "Reversal",
      manageButton: "Inspect & reverse",
      viewOnlyButton: "View lines & source",
      detailTitle: "Journal lines & source traceability",
      sourceTraceLabel: "Posting source",
      payloadHashLabel: "Payload hash",
      viewOriginalJournalButton: "View original journal",
      viewReversalJournalButton: "View reversal journal",
      colLineAccount: "Account",
      colLineMemo: "Line memo",
      colLineDebit: "Debit (IDR)",
      colLineCredit: "Credit (IDR)",
      reverseSectionTitle: "Compensating reversal",
      reverseDateLabel: "Reversal posting date",
      reverseReasonLabel: "Written reversal reason",
      reverseReasonPlaceholder: "Correction for misclassified expense",
      reverseButton: "Post reversal journal",
      reverseBusy: "Posting reversal...",
      coaTitle: "Company chart of accounts",
      addAccountTitle: "Create new ledger account",
      accountCodeLabel: "Account code",
      accountNameLabel: "Account name",
      accountTypeLabel: "Account type",
      accountCategoryLabel: "Category",
      parentAccountLabel: "Parent account",
      noParentOption: "No parent (top level)",
      allowPostingCheck: "Allow direct ledger postings (non-header)",
      controlAccountCheck: "Subledger control account",
      createAccountButton: "Save ledger account",
      createAccountBusy: "Saving account...",
      headerGroupTag: "Header group",
      postableTag: "Postable",
      controlTag: "Control",
      deactivateAccountButton: "Deactivate",
      activateAccountButton: "Activate",
      mappingsTitle: "Mandatory subledger account mappings (13 purposes)",
      colPurpose: "Posting purpose",
      colMappedAccount: "Mapped account",
      colMappingAction: "Action",
      saveMappingButton: "Save",
      periodsTitle: "Company fiscal periods",
      addPeriodTitle: "Open new fiscal period",
      periodCodeLabel: "Period code",
      fiscalYearLabel: "Fiscal year",
      periodNumberLabel: "Period #",
      startDateLabel: "Start date",
      endDateLabel: "End date",
      createPeriodButton: "Open period",
      createPeriodBusy: "Opening period...",
      periodCloseStripTitle: "Period closing controls",
      dateRangeMobileLabel: "Date window",
      closePeriodNoteLabel: "Close note",
      closePeriodNotePlaceholder: "Monthly close",
      closePeriodButton: "Close period",
      lockPeriodButton: "Hard lock",
      taxCodesTitle: "Effective-dated tax code matrix",
      addTaxCodeTitle: "Create configurable tax code",
      taxCodeLabel: "Tax code",
      taxNameLabel: "Tax rule name",
      taxFamilyLabel: "Tax family",
      taxDirectionLabel: "Direction",
      taxTreatmentLabel: "Treatment",
      nominalRateLabel: "Nominal rate (%)",
      dppNumeratorLabel: "DPP numerator",
      dppDenominatorLabel: "DPP denominator",
      effectiveFromLabel: "Effective from",
      taxAccountLabel: "ledger tax account",
      noAccountOption: "Not directly linked",
      requiresEvidenceCheck: "Requires documentary evidence",
      requiresNpwpCheck: "Requires counterparty NPWP",
      taxNoteLabel: "Reference note",
      createTaxButton: "Save tax code",
      createTaxBusy: "Saving tax code...",
      taxPreviewTitle: "Explicit tax determination preview",
      selectTaxCodeOption: "— Select explicitly —",
      taxPreviewCodeLabel: "Select explicit tax code",
      taxPreviewAmountLabel: "Gross transaction amount (IDR)",
      taxPreviewDateLabel: "Transaction date",
      taxPreviewNpwpCheck: "Counterparty has valid NPWP",
      taxPreviewEvidenceCheck: "Documentary evidence (faktur / FTZ) provided",
      taxPreviewButton: "Evaluate tax & base",
      taxPreviewBusy: "Evaluating...",
      taxPreviewBaseLabel: "Taxable base (DPP)",
      taxPreviewTaxLabel: "Computed tax amount",
      taxPreviewRateLabel: "Effective rate",
      taxPreviewBlockedLabel: "Compliance gate",
      periodStatusLabels: {
        OPEN: "Open",
        CLOSED: "Closed",
        LOCKED: "Locked",
      },
      accountTypeLabels: {
        ASSET: "Asset",
        LIABILITY: "Liability",
        EQUITY: "Equity",
        REVENUE: "Revenue",
        EXPENSE: "Expense",
      },
      normalBalanceLabels: {
        DEBIT: "Debit",
        CREDIT: "Credit",
      },
      mappingPurposeLabels: {
        INVENTORY_ASSET: "Inventory asset",
        GRNI_CLEARING: "Received, not yet billed clearing",
        AP_TRADE_CONTROL: "Accounts payable control",
        AR_TRADE_CONTROL: "Accounts receivable control",
        PURCHASE_PRICE_VARIANCE: "Purchase price variance",
        PPN_INPUT_TAX: "PPN input tax receivable",
        PPN_OUTPUT_TAX: "PPN output tax payable",
        PPH_WITHHOLDING_PAYABLE: "PPh withholding payable",
        BANK_OUTBOUND_CLEARING: "Bank outbound clearing",
        BANK_MAIN_OPERATING: "Main operating cash / bank",
        SALES_REVENUE_DEFAULT: "Default sales revenue",
        COGS_DEFAULT: "Default cost of goods sold",
        RETAINED_EARNINGS: "Retained earnings",
        UNBILLED_RECEIVABLE: "Unbilled receivables",
        DEFERRED_REVENUE: "Deferred revenue",
        PREPAID_EXPENSE: "Prepaid expenses",
        INTERCOMPANY_DUE_FROM: "Intercompany due from",
        INTERCOMPANY_DUE_TO: "Intercompany due to",
      },
      accountCategoryLabels: {
        HEADER_GROUP: "Header group (Non-Posting)",
        UNBILLED_RECEIVABLE: "Unbilled receivables",
        DEFERRED_REVENUE: "Deferred revenue",
        PREPAID_EXPENSE: "Prepaid expenses",
        INTERCOMPANY_DUE_FROM: "Intercompany due from",
        INTERCOMPANY_DUE_TO: "Intercompany due to",
        CASH_BANK: "Cash & bank",
        BANK_OUTBOUND_CLEARING: "Bank outbound clearing",
        ACCOUNTS_RECEIVABLE: "Accounts receivable",
        INVENTORY_ASSET: "Inventory asset",
        TAX_RECEIVABLE: "Input tax receivable",
        GRNI_ACCRUAL: "Received, not yet billed accrual",
        ACCOUNTS_PAYABLE: "Accounts payable",
        TAX_PAYABLE: "Output tax payable",
        WITHHOLDING_TAX_PAYABLE: "Withholding tax payable",
        EQUITY_CAPITAL: "Equity capital",
        SALES_REVENUE: "Sales revenue",
        COGS_EXPENSE: "Cost of goods sold",
        PURCHASE_PRICE_VARIANCE: "Purchase price variance",
        OPERATING_EXPENSE: "Operating expense",
        GENERAL: "General",
      },
      taxFamilyLabels: {
        PPN: "PPN (Value-Added tax)",
        PPH: "PPh (withholding income tax)",
      },
      taxDirectionLabels: {
        INPUT: "Input tax",
        OUTPUT: "Output tax",
        WITHHOLDING: "Withholding",
      },
      taxTreatmentLabels: {
        STANDARD_TAXABLE: "Standard taxable rate",
        SPECIAL_DPP_11_12: "Special taxable base (11/12 DPP)",
        ZERO_RATED: "Zero-Rated / export",
        EXEMPT: "Exempt",
        NOT_COLLECTED_FACILITY: "Not collected (special facility)",
        WITHHOLDING_DEDUCTION: "Withholding deduction",
      },
      taxReviewLabels: {
        UNREVIEWED_CONFIGURABLE: "Configurable template (awaiting review)",
        REVIEWED_INTERNAL: "Internally reviewed",
      },
      fiscalYears: {
        title: "Fiscal years",
        intro: "A fiscal year is the calendar year: 12 monthly periods plus adjustment period 13 dated 31 December. Closing the year posts a closing journal to Retained Earnings.",
        createLabel: "New fiscal year",
        createButton: "Create 13 periods",
        createBusy: "Creating periods...",
        empty: "No fiscal years yet. Create a fiscal year to open its periods.",
        colYear: "Year",
        colStatus: "Status",
        colPeriods: "Periods 1–12 closed",
        colAdjustment: "Period 13",
        colClosing: "Closing journal",
        colAction: "Action",
        statusOpen: "Open",
        statusClosed: "Closed",
        adjustmentMissing: "Not created",
        closedBy: "Closed by",
        reopenedReason: "Reopened",
        readyToClose: "Ready to close",
        blockersLabel: "Cannot close yet",
        closeNoteLabel: "Year-end close note",
        closeButton: "Close fiscal year",
        closeBusy: "Closing year...",
        closeHint: "Requires identity re-verification. The closing journal posts in period 13, then period 13 is closed.",
        reopenReasonLabel: "Reason to reopen",
        reopenButton: "Request year reopen",
        reopenBusy: "Requesting...",
        reopenRequested: "Reopen request saved; it waits for approval on the Reports page.",
        softLocksLabel: "Soft locks",
        auditNumberLabel: "Audit no.",
        lockAp: "Lock A/P",
        lockAr: "Lock A/R",
        lockAll: "Lock all",
        lockPermanent: "Lock permanently",
        reopenReasonRequired: "Write the reason for reopening the fiscal year.",
        yearInvalid: "Fiscal year must be between 2000 and 2100.",
        adjustmentTag: "Adjustment",
        blocker_fiscal_year_already_closed: "Year already closed",
        blocker_fiscal_year_periods_missing: "Some of periods 1–13 are not created",
        blocker_fiscal_year_periods_not_closed: "Not all of periods 1–12 are closed",
        blocker_adjustment_period_not_open: "Period 13 is not open",
        blocker_prior_fiscal_year_not_closed: "Previous fiscal year is not closed",
        blocker_retained_earnings_unmapped: "Retained earnings account is not mapped",
      },
      journalRequests: {
        sectionTitle: "Journal requests",
        sectionLead: "Requests wait for approval by another person before a journal is posted.",
        referenceLabel: "Reference",
        referencePlaceholder: "JRN-MANUAL-2026-11-001",
        autoReverseLabel: "Auto-reversal date (optional)",
        autoReverseHint: "Leave blank when this journal must not reverse automatically in the next period.",
        adjustmentPeriodLabel: "Post to adjustment period (31 dec)",
        adjustmentPeriodHint: "Only for year-end corrections dated 31 December after the December period is closed.",
        adjustmentPeriodTag: "Adjustment period",
        submitButton: "Submit journal for approval",
        submitBusy: "Submitting journal...",
        submittedNotice: "The journal request is PENDING. Another person with approval permission must approve it before the journal is posted.",
        statusFilterAll: "All statuses",
        empty: "No journal requests match this filter.",
        loading: "Loading journal requests...",
        loadError: "Journal requests could not be loaded.",
        colReference: "Reference",
        colKind: "Kind",
        colPostingDate: "Date",
        colAmount: "Amount",
        colStatus: "Status",
        colPreparer: "Preparer",
        detailTitle: "Journal request detail",
        linesTitle: "Request lines",
        decisionHistoryTitle: "Decision history",
        preparedByLabel: "Prepared by",
        decidedByLabel: "Decided by",
        noDecision: "No decision yet.",
        approveButton: "Approve",
        rejectButton: "Reject",
        cancelButton: "Cancel request",
        approveNoteLabel: "Decision note (optional to approve, required to reject)",
        rejectReasonLabel: "Rejection reason (required)",
        decisionBusy: "Processing decision...",
        cancelBusy: "Cancelling...",
        preparerSelfApprovalNotice: "You prepared this request. A preparer cannot approve their own request; approval must come from another person.",
        requestedByUnknown: "Preparing user",
        kindStandard: "Standard",
        kindReversal: "Reversal",
        statusPending: "Pending",
        statusApproved: "Approved",
        statusRejected: "Rejected",
        statusCancelled: "Cancelled",
        postedJournalLabel: "Posted journal",
        autoReversalJournalLabel: "Automatic reversal journal",
        reversalOfJournalLabel: "Reverses journal",
        viewPostedJournal: "View journal",
        requestReversalTitle: "Request reversal",
        requestReversalButton: "Request reversal",
        requestReversalBusy: "Requesting reversal...",
        reversalRequestNotice: "The reversal request is PENDING and must be approved by another person.",
        subledgerReversalNotice: "Subledger journals are reversed from their owning document, not as manual journals.",
      },
      validation: {
        memoRequired: "Enter a journal description.",
        sourceKeyRequired: "Enter a source key.",
        postingDateRequired: "Choose a posting date.",
        accountCodeRequired: "Enter a ledger account code (2–32 characters).",
        accountNameRequired: "Enter a ledger account name.",
        periodCodeRequired: "Enter a period code (e.g., 2026-12).",
        periodYearInvalid: "Fiscal year must be between 2000 and 2100.",
        periodNumberInvalid: "Period number must be between 1 and 13.",
        periodDatesInvalid: "End date must be on or after start date.",
        taxCodeRequired: "Enter a tax code (2–32 characters).",
        taxNameRequired: "Enter a tax rule name.",
        taxRateInvalid: "Nominal tax rate must be between 0% and 100%.",
        taxDppInvalid: "DPP numerator must be >= 1 and <= DPP denominator.",
        taxEffDateRequired: "Choose the effective start date.",
        taxPreviewAmountInvalid: "Gross transaction amount must exceed zero.",
        reversalDateRequired: "Choose a reversal posting date.",
        reversalReasonRequired: "Enter a written reversal reason.",
      },
      errors: {
        unbalanced_journal: "Journal is unbalanced: Total Debit must equal Total Credit.",
        invalid_journal_lines: "At least 2 valid single-sided lines with positive amounts are required.",
        unsupported_currency_mvp: "Ledger postings currently require the company's company currency.",
        period_not_found_for_date: "No fiscal period is configured covering this posting date.",
        period_closed: "This fiscal period is closed or locked and rejects new postings.",
        duplicate_posting_source_conflict: "This source key is already used with a different payload.",
        account_not_postable: "Header or non-postable accounts cannot receive journal lines or mappings.",
        account_inactive: "Inactive ledger accounts cannot be used for posting.",
        foreign_or_missing_account: "ledger account was not found in this legal company.",
        mapping_account_type_mismatch: "Account type does not satisfy the selected mapping purpose.",
        gl_account_code_conflict: "ledger account code already exists in this legal company.",
        overlapping_period_dates: "Date range overlaps with an existing fiscal period.",
        financial_period_conflict: "Fiscal period code or year/number already exists.",
        period_not_open: "This fiscal period is already closed.",
        journal_already_reversed: "This journal entry has already been reversed.",
        cannot_reverse_reversal_journal: "A reversal journal cannot itself be reversed.",
        explicit_tax_code_required: "An explicit effective-dated tax code must be selected.",
        tax_code_not_effective_on_date: "Selected tax code is inactive or outside its effective window.",
        tax_code_conflict: "A tax code with the same code and effective date already exists.",
        control_account_manual_posting_blocked:
          "A subledger control account cannot be posted through a manual journal. Use its owning subledger document.",
        four_eyes_violation:
          "The preparer cannot approve their own request. Ask another person to approve it.",
        journal_request_reference_conflict:
          "This reference is already in use by another active journal request.",
        journal_request_already_decided:
          "This journal request has already been decided. Reload its details.",
        journal_reversal_request_pending:
          "A reversal request for this journal is already pending.",
        subledger_journal_reversal_blocked:
          "A subledger journal must be reversed from its owning document.",
        insufficient_entity_permission: "You do not hold required finance permissions on this company.",
        fiscal_year_already_closed: "This fiscal year is already closed.",
        fiscal_year_periods_missing: "Create all of periods 1–13 before closing the fiscal year.",
        fiscal_year_periods_not_closed: "Close periods 1–12 first.",
        adjustment_period_not_open: "Adjustment period 13 must be open to close the year.",
        prior_fiscal_year_not_closed: "Close the previous fiscal year first.",
        retained_earnings_unmapped: "Map the Retained Earnings account before closing the fiscal year.",
        fiscal_year_reopen_reason_required: "Write the reason for reopening the fiscal year.",
        fiscal_year_not_closed: "This fiscal year is not closed.",
        prior_period_not_closed: "Close the earlier periods first.",
        dispatched_uninvoiced_unacknowledged: "Review the dispatched-but-uninvoiced list in Reports before closing.",
        recognition_required: "Post recognition due before closing the period.",
        reopen_request_pending: "A reopen request is already waiting.",
        period_soft_locked: "The period is locked for this area; posting needs the lock-override permission.",
        period_must_be_closed_before_lock: "Close the period before locking it permanently.",
        fiscal_year_closed: "The fiscal year is closed; reopen the fiscal year instead of its periods.",
        next_fiscal_year_closed: "The next fiscal year is closed; reopen it first.",
        period_locked_reopen_blocked: "The period is permanently locked and cannot be reopened.",
        fiscal_year_period_shape_conflict: "A period of another year overlaps this calendar year.",
        invalid_fiscal_year: "Fiscal year must be between 2000 and 2100.",
        adjustment_period_date_invalid: "Adjustment-period postings must be dated 31 December.",
        period_balance_projection_mismatch: "Period balances do not match journal lines; close is blocked. Contact an administrator.",
        period_close_control_variance: "Control accounts differ from their subledgers; resolve before closing.",
        trial_balance_unbalanced: "The trial balance does not balance; close is blocked.",
        step_up_required: "Re-verify your identity, then repeat this action.",
      },
    },
    procurement: {
      pageTitle: "Purchase orders",
      backToOverview: "Company overview",
      loadErrorTitle: "Failed to load procurement & PO workspace",
      retryButton: "Reload data",
      readOnlyBanner: "Read-only mode: you can view procurement data but cannot create drafts, revisions, or approve.",
      governanceNotice: "Deliveries must match the ordered quantity exactly, and every purchase order needs approval from a second person.",
      tabListLabel: "Purchase order navigation",
      tabs: {
        list: "Purchase orders",
        editor: "Create or edit a draft",
      },
      searchPlaceholder: "Search by order number, draft or delivery location",
      allStatusesOption: "All statuses",
      poListHeading: "All purchase orders",
      emptyList: "No purchase orders match this filter.",
      colPoNumber: "Order",
      colSupplier: "Supplier and delivery",
      colDates: "Date and terms",
      colRevision: "Version",
      colTotals: "Total and quantity",
      colStatus: "Status",
      colAction: "Action",
      orderDateShort: "Order date",
      expectedDateShort: "Expected",
      revisionPrefix: "Version",
      openDraftBadge: "Open revision",
      openQtySuffix: "open",
      manageActionButton: "Open",
      pendingSelfActionButton: "View",
      reviewActionButton: "Review",
      readOnlyActionButton: "View",
      selectPoPrompt: "Select a purchase order row above to inspect its versions, comparison diffs, and commitment controls.",
      detailHeadingPrefix: "Purchase order",
      snapshotHashLabel: "Version hash:",
      destinationLabel: "Deliver to:",
      termsLabel: "Payment terms:",
      termsDaysSuffix: "days",
      toleranceLabel: "Tolerance Policy:",
      createdByLabel: "Created by:",
      submittedByLabel: "Sent for approval by:",
      decidedByLabel: "Decided by:",
      changeReasonLabel: "Revision Change Reason:",
      notesLabel: "Commercial Notes:",
      commitmentHeading: "Receiving progress",
      orderedBaseLabel: "Ordered",
      acceptedBaseLabel: "Accepted into stock",
      remainingOpenLabel: "Still to receive",
      receivingProgressLabel: "Progress",
      downstreamRefsLabel: "Related documents:",
      revisionHistoryLabel: "Versions",
      frozenBadge: "Locked",
      editableBadge: "Draft",
      lineTableHeading: "Lines",
      colLineNo: "#",
      colItem: "Item",
      colQtyUom: "Quantity",
      colBaseConversion: "Base units",
      colUnitPrice: "Unit price",
      colTax: "Tax",
      colLineTotal: "Subtotal",
      subtotalLabel: "Subtotal:",
      ppnTotalLabel: "VAT (PPN):",
      whtTotalLabel: "Estimated withholding tax:",
      grandTotalLabel: "Total:",
      diffHeading: "Approval comparison diff",
      diffHeaderTitle: "Commercial header changes",
      diffLinesTitle: "Line item changes",
      diffTotalDeltaLabel: "Grand Total Delta:",
      diffBaseQtyDeltaLabel: "Base units delta:",
      diffNoHeaderChanges: "No commercial header field changes versus baseline revision.",
      colDiffLineKey: "Line key",
      colDiffChange: "Change",
      colDiffPrevious: "Previous baseline",
      colDiffCurrent: "Current revision",
      colDiffSubtotal: "Subtotal change",
      stickyBarHeading: "Approval and changes",
      selfApprovalBlockedBanner: "Independent approval control: you submitted this revision, so approval controls are locked. Ask an independent authorized approver to decide.",
      pendingApprovalNote: "This version is permanently frozen pending review by a second approver.",
      decisionReasonLabel: "Decision reason",
      decisionReasonPlaceholder: "Pricing & terms verified",
      approveRevisionButton: "Approve PO revision",
      approveRevisionBusy: "Approving...",
      rejectRevisionButton: "Reject revision",
      rejectRevisionBusy: "Rejecting...",
      editDraftButton: "Resume draft edit",
      submitRevisionButton: "Freeze & submit for approval",
      submitRevisionBusy: "Submitting...",
      amendmentHeading: "Create amendment revision from approved PO",
      amendmentReasonLabel: "Amendment / revision reason",
      amendmentReasonPlaceholder: "Reason for price / qty update",
      createAmendmentButton: "Change an approved order",
      createAmendmentBusy: "Creating Revision...",
      shortCloseHeading: "Authorize remaining commitment close (Short-Close)",
      closeReasonLabel: "Short-close justification",
      closeReasonPlaceholder: "e.g., Supplier discontinued remaining units by mutual agreement",
      shortCloseButton: "Close the remaining quantity",
      shortCloseBusy: "Closing...",
      cancelPoHeading: "Cancel purchase order (no downstream receipts)",
      cancelReasonLabel: "Cancellation reason",
      cancelReasonPlaceholder: "e.g., Cancelled prior to supplier dispatch",
      cancelPoButton: "Cancel PO",
      cancelPoBusy: "Cancelling...",
      cancelBlockedNote: "Downstream receiving or billing references exist, so cancellation/deletion is blocked; use authorized Short-Close instead.",
      terminalPoControlNote: "This purchase order commitment is in a terminal state (closed / cancelled); versions remain permanently locked with no further change actions.",
      editorCreateTitle: "Draft new purchase order",
      editorEditDraftTitle: "Edit draft purchase order revision",
      supplierLabel: "Company-eligible supplier",
      selectSupplierOption: "— select active supplier —",
      orderDateLabel: "Order date",
      expectedDateLabel: "Expected delivery",
      destinationInputLabel: "Delivery destination",
      destinationPlaceholder: "Jakarta central warehouse",
      termsInputLabel: "Payment terms (days)",
      toleranceSelectLabel: "Overdelivery tolerance policy",
      editorNotesLabel: "PO commercial notes",
      editorNotesPlaceholder: "Delivery instructions, warranty terms, or quotation ref",
      editorChangeReasonLabel: "Revision change reason",
      editorChangeReasonPlaceholder: "Summarize pricing, quantity, or schedule updates",
      linesSectionHeading: "Purchase lines (unit conversion & explicit tax)",
      addLineButton: "Add line item",
      removeLineButton: "Remove line",
      lineItemLabel: "Catalogue item",
      selectItemOption: "— select Purchase-Eligible item —",
      lineUomLabel: "Order unit",
      lineQtyLabel: "Order qty",
      linePriceLabel: "Unit price (IDR)",
      lineTaxLabel: "Tax code",
      noTaxOption: "No tax",
      lineDescLabel: "Line description",
      lineDescPlaceholder: "Line notes or packaging details",
      linePreviewBasePrefix: "Base units:",
      linePreviewTaxPrefix: "Tax:",
      od01NoticeLine: "Excess delivery tolerance locked at 0% on all lines.",
      saveDraftOnlyButton: "Save draft",
      saveAndSubmitButton: "Save & submit for approval",
      editorBusy: "Saving PO...",
      cancelEditorButton: "Back to PO list",
      poStatusLabels: {
        DRAFT: "Draft",
        PENDING_APPROVAL: "Pending approval",
        APPROVED: "Approved",
        CLOSED: "Closed",
        CANCELLED: "Cancelled",
      },
      revisionStatusLabels: {
        DRAFT: "Draft",
        PENDING_APPROVAL: "Pending approval",
        APPROVED: "Approved",
        REJECTED: "Rejected",
        SUPERSEDED: "Superseded",
        CANCELLED: "Cancelled",
      },
      receivingProgressLabels: {
        NOT_APPLICABLE: "Not applicable",
        NOT_RECEIVED: "Not received",
        PARTIALLY_RECEIVED: "Partially received",
        FULLY_RECEIVED: "Fully received",
        SHORT_CLOSED: "Short-closed",
      },
      diffChangeLabels: {
        ADDED: "Added",
        MODIFIED: "Modified",
        REMOVED: "Removed",
        UNCHANGED: "Unchanged",
      },
      headerFieldLabels: {
        supplier: "Supplier",
        orderDate: "Order date",
        expectedDeliveryDate: "Expected delivery",
        deliveryDestination: "Delivery destination",
        paymentTermsDays: "Payment terms (days)",
      },
      itemKindLabels: {
        STOCKED_GOOD: "Stocked good",
        NON_STOCK_SERVICE: "Service / Non-Stock",
      },
      validation: {
        supplierRequired: "Select an eligible active supplier for this legal company.",
        orderDateRequired: "Choose an order date.",
        expectedDateBeforeOrder: "Expected delivery date cannot precede the order date.",
        destinationRequired: "Enter a delivery warehouse or destination.",
        paymentTermsInvalid: "Payment terms must be an integer between 0 and 365 days.",
        linesRequired: "Add at least one valid purchase order line item.",
        lineItemRequired: "Each line requires selecting an eligible catalogue item.",
        lineQtyInvalid: "Order quantity must be greater than zero.",
        linePriceInvalid: "Unit price must be greater than zero.",
        decisionReasonRequired: "Provide a written approval or rejection reason.",
        amendmentReasonRequired: "Enter a written reason for creating the amendment revision.",
        closeReasonRequired: "Enter a written justification for short-closing the PO.",
        cancelReasonRequired: "Enter a written reason for cancelling this PO.",
      },
      errors: {
        supplier_not_eligible_for_entity: "Selected partner is inactive or restricted from supplying this legal company.",
        item_not_eligible_for_entity_purchase: "Selected item is inactive or restricted from purchasing in this company.",
        unsupported_uom_conversion: "No active unit conversion factor exists for the selected item and unit.",
        fractional_discrete_base_quantity: "Discrete base quantity cannot evaluate to a fractional decimal.",
        od01_overdelivery_tolerance_blocked: "Non-zero excess delivery tolerance or unlimited flags are blocked until the policy is approved.",
        four_eyes_self_approval_forbidden: "Independent approval prohibits approving or deciding your own submitted PO revision.",
        approval_already_decided: "This purchase order approval request has already been decided.",
        po_revision_frozen_immutable: "This version is permanently frozen; create a new revision instead.",
        po_has_downstream_references: "PO already has downstream references and cannot be cancelled; use Short-Close.",
        po_has_open_revision_before_close: "Decide or cancel open draft/pending revisions before short-closing.",
        po_open_revision_exists: "An open draft or pending approval revision already exists for this PO.",
        duplicate_po_number: "This PO number already exists inside this legal company.",
        po_delete_forbidden: "Purchase orders cannot be deleted; use cancel or close the remaining quantity.",
        counterparty_npwp_required_for_rate: "Selected tax rule requires a valid supplier NPWP.",
        tax_code_not_effective_on_date: "Selected tax code is inactive on this PO order date.",
        insufficient_entity_permission: "Your active grants do not permit this procurement or approval operation.",
      },
    },
    receiving: {
      pageTitle: "Receiving",
      backToOverview: "Company overview",
      loadErrorTitle: "Failed to load dock receiving workspace",
      retryButton: "Reload data",
      readOnlyBanner:
        "Read-only mode: Your role can monitor dock arrivals and inspection history without recording receipts or releasing custody.",
      gateOneZeroValuationBanner:
        "Goods at the dock aren't in stock yet. They're added to stock and valued once accepted.",
      od01PolicyBanner:
        "Deliveries above the ordered quantity stay at the dock until the purchase order is changed.",
      tabListLabel: "Dock receiving navigation",
      tabs: {
        ledger: "Receipts",
        arrival: "Record a delivery",
      },
      stats: {
        totalReceipts: "Receipts",
        deliveredBase: "Delivered",
        heldBase: "On hold",
        releasedBase: "Released to stock",
        rejectedBase: "Rejected",
        linkedGlJournals: "Ledger journals posted",
      },
      filterSearchLabel: "Search GRN, PO, delivery note, supplier",
      filterSearchPlaceholder: "Search by receipt, order or delivery note",
      filterStatusLabel: "Filter GRN status",
      allStatusesOption: "All statuses",
      refreshButton: "Refresh",
      registerCardTitle: "Deliveries",
      emptyLedgerTitle: "No dock receipts recorded",
      emptyLedgerBody:
        "No physical dock arrivals exist in this legal entity yet. Record a supplier delivery against an approved PO using Record Dock Arrival.",
      colReceipt: "Receipt",
      colPoAndSupplier: "Purchase order and supplier",
      colStationAndDate: "Dock and date",
      colQuantities: "Quantities",
      colStatus: "Status",
      colAction: "Action",
      openDetailButton: "Open",
      activeDetailButton: "Inspecting",
      arrivalCardTitle: "Record physical arrival at receiving dock",
      arrivalNoEligiblePosTitle: "No approved POs eligible for receiving",
      arrivalNoEligiblePosBody:
        "Dock receiving is open only for purchase orders with an approved open revision containing stocked goods.",
      arrivalOpenPoModuleHint: "Approve the purchase order revision in Procurement before recording arrival.",
      poSelectorLabel: "Select approved purchase order",
      poSelectorPlaceholder: "Choose delivered PO...",
      deliveryNoteLabel: "Supplier delivery note (surat jalan)",
      deliveryNotePlaceholder: "e.g. SJ-2026-1118-01",
      receivedDateLabel: "Arrival date",
      receivingStationLabel: "Receiving dock / station",
      receivingStationPlaceholder: "e.g. Jakarta main dock · bay 2",
      vehicleRefLabel: "Vehicle / seal ref (optional)",
      vehicleRefPlaceholder: "e.g. B 9104 UX · Seal A-09",
      documentRefLabel: "Delivery note document ref (optional)",
      documentRefPlaceholder: "e.g. SCAN-SJ-001.pdf",
      arrivalNotesLabel: "Dock arrival notes (optional)",
      arrivalNotesPlaceholder: "e.g. Partial batch 1 delivery, carrier seal intact",
      arrivalLinesHeading: "PO lines & physically delivered quantities",
      colPoLine: "Line & stock item",
      colOrderedRemaining: "Ordered & remaining cap",
      colDeliveredQty: "Delivered qty & unit",
      colArrivalFlags: "Initial flag & reason",
      deliveredQtyPlaceholder: "0",
      uomSelectLabel: "unit",
      flagForInspectionLabel: "Hold initially for dock inspection",
      discrepancyReasonLabel: "Discrepancy / condition code",
      discrepancyNotesPlaceholder: "Discrepancy or packaging damage notes...",
      conditionEvidencePlaceholder: "Photo or inspection memo reference...",
      arrivalConvertedBasePrefix: "Converted base quantity",
      arrivalOd01ExcessPreview:
        "Excess delivery warning: delivered quantity exceeds remaining PO commitment by {excess} {uom}. Excess must remain held at dock or be rejected unvalued upon inspection.",
      submitArrivalButton: "Record dock arrival (unvalued)",
      submitArrivalBusy: "Recording arrival...",
      arrivalSuccessPrefix: "Dock arrival recorded:",
      arrivalReplaySuffix: "(Repeat submission confirmed — no duplicates created)",
      detailCardTitle: "GRN detail & dock custody inspection",
      loadingDetail: "Loading receipt details...",
      selectReceiptPromptTitle: "Select a dock receipt",
      selectReceiptPromptBody:
        "Select a row in the Dock Receipt Register to inspect base-quantity conservation, adjust custody splits, and audit the dock custody history.",
      fieldReceiptNumber: "Receipt number (GRN)",
      fieldPoRef: "Frozen PO reference",
      fieldSupplier: "Supplier on record",
      fieldDeliveryNote: "Delivery note (SJ)",
      fieldStation: "Dock & arrival date",
      fieldVehicleRef: "Vehicle / seal",
      fieldDocumentRef: "Document evidence",
      fieldFinancialPosting: "Arrival accounting impact",
      noGlPostingBadge: "No ledger postings",
      fieldReceivedBy: "Recorded by",
      fieldLineCustody: "Per-Line custody & base quantity conservation",
      colCustodyLine: "Item line & unit",
      colBaseSplit: "Delivered / pending / held / released / rejected",
      colValuedAccepted: "Valued accepted",
      colOd01Excess: "Cap & excess delivery",
      dockCheckFormHeading: "Record dock inspection & custody disposition",
      dockCheckReadOnlyNote:
        "Read-only mode active; custody disposition controls are disabled for your role.",
      conservationFormulaLabel: "Always balanced: pending + on hold + released + rejected = delivered",
      conservationBalancedTag: "Matches physical delivery",
      conservationMismatchTag: "Must equal physically delivered",
      od01CapLabel: "Approved PO release cap",
      excessDeliveryLabel: "Excess delivery",
      od01CapExceededTag: "Exceeds approved PO cap — hold excess or amend PO first",
      presetReleaseWithinCap: "Release within PO cap",
      presetHoldAll: "Hold all",
      presetRejectAll: "Reject unvalued",
      pendingQtyLabel: "Pending check",
      heldQtyLabel: "Dock held",
      releasedQtyLabel: "Released for stock acceptance",
      rejectedQtyLabel: "Rejected unvalued",
      inspectionNotesLabel: "Dock inspection notes",
      inspectionNotesPlaceholder: "e.g. 4 PCS crushed box rejected; 20 PCS released for stock acceptance",
      evidenceRefLabel: "Inspection evidence / report ref (optional)",
      evidenceRefPlaceholder: "e.g. QC-MEMO-019",
      submitDockCheckButton: "Save dock inspection",
      submitDockCheckBusy: "Saving custody split...",
      dockCheckSuccessBanner: "Dock custody split and audit trail updated with no journal postings.",
      historyCardTitle: "Dock inspection audit trail",
      emptyHistoryBody: "No subsequent dock checks have been recorded after initial arrival.",
      colCheckedAt: "Checked at (WIB)",
      colTransition: "Custody transition",
      colSplitSnapshot: "Split (base units)",
      colReasonAndActor: "Reason, notes & inspector",
      receiptStatusLabels: {
        ARRIVED: "Arrived at dock",
        IN_DOCK_INSPECTION: "In dock inspection",
        RELEASED_FOR_ACCEPTANCE: "Released to stock",
        PARTIALLY_ACCEPTED: "Partially accepted (valued)",
        VALUED_ACCEPTED: "In stock",
        FULLY_REJECTED_UNVALUED: "Fully rejected (unvalued)",
      },
      custodyStatusLabels: {
        ARRIVED: "Arrived at dock",
        DOCK_CHECK_PENDING: "Pending dock check",
        DOCK_HELD: "Held at dock",
        DOCK_REJECTED: "Rejected unvalued",
        DOCK_RELEASED: "Released for stock acceptance",
      },
      discrepancyReasonLabels: {
        NONE: "No discrepancy / intact",
        DAMAGED_PACKAGING: "Damaged packaging",
        WET_OR_DEFECTIVE_GOODS: "Wet or defective goods",
        OVERDELIVERY_OD01_HOLD: "Excess delivery held",
        WRONG_ITEM_OR_SPEC: "Wrong item or specification",
        MISSING_SUPPLIER_DOCS: "Missing supplier documents",
      },
      defaultReceivingStation: "Main dock",
      hashPrefix: "Version:",
      remainingCapPrefix: "Remaining cap",
      capPrefix: "Cap",
      discrepancyNotesLabel: "Discrepancy / packaging notes (optional)",
      conditionEvidenceLabel: "Condition evidence ref (optional)",
      splitCodes: {
        delivered: "delivered",
        pending: "pending",
        held: "on hold",
        released: "released",
        rejected: "rejected",
      },
      stockStatusLabels: {
        UNRESTRICTED: "Unrestricted available",
        QUALITY_INSPECTION: "Quality inspection hold",
        BLOCKED: "Blocked inventory",
      },
      gate2: {
        sectionTitle: "Stock acceptance — moving-average valuation & accrual",
        od04Notice:
          "Accepting valued stock posts the inventory and received, not yet billed entries in one transaction, then recalculates moving-average cost with decimal precision.",
        readOnlyPermissionNote:
          "Your role grants do not include receiving.accept in this legal entity; valuation preview remains read-only.",
        acceptanceDateLabel: "Valued posting date",
        stockStatusLabel: "Destination stock status",
        notesLabel: "Valued acceptance notes (optional)",
        notesPlaceholder: "e.g. Batch 2 accepted into main stockroom",
        colItem: "Line & item (base unit)",
        colReleasedRemaining: "Remaining released",
        colAcceptQty: "Accept quantity (base)",
        previewButton: "Calculate valuation & ledger preview",
        previewBusy: "Calculating preview...",
        confirmButton: "Confirm valued acceptance",
        confirmBusy: "Posting stock & accrual...",
        previewStaleNotice:
          "Inputs changed after preview calculation. Recalculate preview before confirming.",
        previewCardTitle: "Moving-Average recalculation & balanced ledger preview",
        colPrevCost: "Before qty / MAC",
        colProjectedCost: "Projected qty / MAC",
        colAcceptedAmt: "Accepted value (IDR)",
        journalPreviewTitle: "Balanced journal preview",
        sideLabels: {
          DEBIT: "Debit",
          CREDIT: "Credit",
        },
        blockedHeading: "Posting blocked (valuation rules / period / custody)",
        successPrefix: "Valued acceptance committed permanently:",
        replaySuffix: "(Repeat submission without duplicate stock or journal postings.)",
        openInventoryLink: "Inspect in inventory & valuation",
        linkedSectionTitle: "Stock acceptances on this GRN",
        emptyLinked: "No stock acceptances posted for this receipt yet.",
        colAcceptanceRef: "Acceptance ref & date",
        colLinkedRefs: "Movement, accrual & ledger journal",
        colAcceptedTotal: "Accepted qty & amount (IDR)",
        gate1GlBadgePrefix: "Dock receipt journal:",
        glBadgePrefix: "Stock acceptance journal:",
        locationLabel: "Destination storage location (optional)",
        locationAutoOption: "Default zone for stock status",
        lotNumberLabel: "Lot / batch number",
        lotNumberPlaceholder: "e.g., LOT-JKT-2611-01",
        lotRequiredBadge: "Lot required",
        lotDisabledNote: "Lot tracking disabled",
        expiryDateLabel: "Expiry date (optional)",
      },
      validation: {
        poRequired: "Select an approved purchase order before recording dock arrival.",
        deliveryNoteRequired: "Enter the supplier delivery note (Surat Jalan) number.",
        receivedDateRequired: "Select the physical arrival date.",
        stationRequired: "Enter the receiving dock or station identifier.",
        arrivalLinesRequired: "Enter a delivered quantity greater than zero on at least one PO line.",
        invalidQtyFormat: "Quantities must be non-negative decimals with up to 6 fractional digits.",
        conservationMismatch:
          "Pending + Held + Released + Rejected must equal the physically delivered base quantity.",
        discrepancyReasonRequired:
          "Select a discrepancy reason or provide notes whenever holding or rejecting goods.",
        acceptanceLinesRequired:
          "Enter a positive valued acceptance quantity on at least one released line.",
      },
      errors: {
        idempotency_key_required: "The submission key is not ready; reload the form and retry.",
        gr_lines_required: "Provide at least one PO line with delivered quantity above zero.",
        duplicate_po_line_in_arrival: "Each PO line can appear only once per dock arrival receipt.",
        invalid_discrepancy_reason: "Invalid discrepancy reason code supplied.",
        duplicate_receipt_idempotency_conflict:
          "This arrival key was already submitted with different delivery quantities.",
        duplicate_dock_check_idempotency_conflict:
          "This dock-check key was already used with a different split payload.",
        foreign_or_missing_purchase_order: "Purchase order was not found inside this legal company.",
        po_not_eligible_for_receiving: "Purchase order is not open with an approved revision for receiving.",
        duplicate_supplier_delivery_note:
          "This supplier delivery note (Surat Jalan) is already recorded in this entity.",
        po_line_not_in_current_approved_revision:
          "A submitted line does not belong to the PO's current approved revision.",
        unsupported_uom_conversion: "No active unit conversion exists between the received unit and base unit.",
        fractional_discrete_base_quantity:
          "Discrete base items cannot convert to a fractional base quantity.",
        od01_overdelivery_release_blocked:
          "Releasing above the approved PO quantity is blocked. Keep excess held at dock or approve a PO amendment first.",
        dock_quantity_conservation_mismatch:
          "Conservation mismatch: Pending + Held + Released + Rejected must equal Physically Delivered.",
        dock_release_below_valued_accepted:
          "Released quantity cannot drop below quantities already accepted as stock.",
        acceptance_lines_required:
          "Provide at least one released receipt line with positive accepted quantity.",
        invalid_stock_status: "Selected inventory destination status is invalid.",
        receipt_fully_rejected_unvalued:
          "Fully rejected dock receipts have no released balance eligible for stock acceptance.",
        non_stocked_item_not_inventory_eligible:
          "Non-stock or service lines cannot enter valued inventory.",
        acceptance_qty_must_be_positive: "Valued acceptance quantity must be positive.",
        acceptance_exceeds_released_quantity:
          "Accepted quantity exceeds the released dock balance; held or rejected quantities cannot enter valued inventory.",
        od04_zero_or_negative_acceptance_value_blocked:
          "Zero or negative monetary valuation entries are blocked.",
        od04_anomalous_valuation_pool_blocked:
          "Item valuation pool is blocked by valuation safety checks and requires resolution before acceptance can continue.",
        duplicate_acceptance_idempotency_conflict:
          "This acceptance request key already belongs to a different acceptance payload.",
        missing_inventory_asset_mapping:
          "Inventory Asset (1300) GL account mapping is missing in Finance configuration.",
        missing_grni_clearing_mapping:
          "The received, not yet billed clearing account (2110) is not yet mapped in Finance settings.",
        period_closed:
          "The fiscal period covering this posting date is CLOSED and refuses accrual journals.",
        period_not_found_for_date:
          "No fiscal period exists covering the chosen posting date.",
        insufficient_entity_permission:
          "Your active role grants do not permit performing this action in this legal entity.",
        concurrency_conflict: "Another transaction modified this record concurrently; reload and retry.",
        lot_required_by_item_policy:
          "This item requires a stock lot number for valued stock acceptance.",
        lot_not_enabled_for_item: "Lot tracking is disabled on this catalog item.",
        location_zone_mismatch:
          "Selected destination location zone does not match the chosen stock status.",
        location_not_found: "Warehouse location was not found in this legal company.",
        location_inactive: "Selected warehouse location is inactive.",
      },
    },
    inventory: {
      pageTitle: "Inventory",
      backToOverview: "Company overview",
      loadErrorTitle: "Unable to load company inventory ledger",
      retryButton: "Reload inventory ledger",
      od04PolicyBanner:
        "Stock is valued at moving-average cost. Items in inspection or blocked keep their value but can't be sold.",
      od10PolicyBanner:
        "Stock can't go below zero or be reserved twice. Moving stock within a warehouse doesn't change its value.",
      tabListLabel: "Inventory module views",
      tabs: {
        positions: "Stock",
        inspections: "Quality checks",
        accruals: "Received, not yet billed",
        movements: "Stock movements",
      },
      stats: {
        stockedItemsWithBalance: "Items in stock",
        carryingValueTotal: "Stock value",
        openGrniTotal: "Received, not yet billed",
        restrictedItemCount: "Items with restricted stock",
      },
      filterSearchLabel: "Search by item, receipt or order",
      filterSearchPlaceholder: "Filter by item, receipt or order...",
      filterStatusLabel: "Filter by status",
      allStockStatuses: "All stock",
      refreshButton: "Refresh",
      positionsCardTitle: "Stock by item",
      emptyPositionsTitle: "No valued inventory balances yet",
      emptyPositionsBody:
        "Confirm a valued stock acceptance in Receiving to initialize stock positions and moving-average valuation pools.",
      colItem: "Item",
      colBuckets: "Available",
      colValuedQty: "Quantity",
      colMovingAverageCost: "Average cost and value",
      colPoolStatus: "Status",
      colAction: "Action",
      inspectLedgerButton: "Stock history",
      activeLedgerButton: "Stock history",
      bucketCodes: {
        unrestricted: "On hand",
        qi: "In inspection",
        blocked: "Blocked",
        available: "Available",
      },
      poolStatusLabels: {
        ACTIVE: "Active",
        BLOCKED: "Blocked by valuation rules",
      },
      stockStatusLabels: {
        UNRESTRICTED: "Unrestricted",
        QUALITY_INSPECTION: "Quality inspection",
        BLOCKED: "Blocked",
      },
      accrualStatusLabels: {
        OPEN: "Open (unbilled)",
        PARTIALLY_CLEARED: "Partially cleared",
        CLEARED: "Cleared",
      },
      movementTypeLabels: {
        PURCHASE_RECEIPT_ACCEPTANCE: "Purchase stock acceptance",
        LOCATION_TRANSFER: "Warehouse location transfer",
        QUALITY_STATUS_CHANGE: "Quality status / hold transition",
        OPERATIONAL_ISSUE: "Operational stock issue",
        PURCHASE_RETURN_OUTBOUND: "Purchase return outbound",
      },
      entryTypeLabels: {
        RECEIPT_ACCEPTANCE: "Valued acceptance",
        OPERATIONAL_ISSUE: "Operational stock issue",
        INVOICE_PRICE_ADJUSTMENT: "Invoice price adjustment",
      },
      accrualsCardTitle: "Receipt accrual subledger (pending invoice match)",
      emptyAccrualsTitle: "No open receipt accruals yet",
      emptyAccrualsBody:
        "Accruals for received, not yet billed goods appear automatically when a valued receipt posts.",
      colAccrualRef: "Accrual ref & date",
      colSourceChain: "Source chain (acceptance / GRN / PO / ledger)",
      colSupplier: "Supplier",
      colOpenVsAccrued: "Remaining open & accrued",
      colAccrualStatus: "Accrual status",
      movementsCardTitle: "Stock movement history",
      emptyMovementsTitle: "No stock movements recorded",
      emptyMovementsBody: "No inventory stock movements exist in this legal company yet.",
      colMovementRef: "Movement ref & date",
      colMovementType: "Type & source document",
      colMovementQtyVal: "Quantity & valuation (IDR)",
      colMovementActor: "Posted by",
      ledgerCardTitle: "Item moving-average valuation ledger",
      loadingLedger: "Loading valuation ledger...",
      selectItemPrompt: "Select any item row above to inspect sequential moving-average recalculations and linked ledger journals.",
      emptyLedgerEntries: "No valuation ledger entries exist for this item yet.",
      colLedgerSeq: "Seq",
      colLedgerSource: "Date, source & ledger journal",
      colLedgerDelta: "Qty delta · unit cost · value",
      colLedgerBeforeAfterCost: "Before → after MAC",
      colLedgerCarrying: "Ending qty & carrying",
      openReceivingLink: "Go to receiving",
      zoneTypeLabels: {
        RECEIVING_STAGING: "Receiving staging",
        STORAGE: "Storage rack",
        QUARANTINE: "Quality quarantine",
        BLOCKED_HOLD: "Blocked hold area",
        DISPATCH: "Dispatch staging",
      },
      lotPolicyLabels: {
        NONE: "No lot tracking",
        OPTIONAL: "Optional lot",
        REQUIRED: "Required lot",
      },
      inspectionStatusLabels: {
        PENDING: "Pending inspection",
        PARTIALLY_DECIDED: "Partially decided",
        COMPLETED: "Completed",
      },
      reservationStatusLabels: {
        ACTIVE: "Active",
        PARTIALLY_CONSUMED: "Partially consumed",
        FULFILLED: "Fulfilled",
        RELEASED: "Released",
      },
      reservationSourceLabels: {
        SALES_ORDER: "Sales order",
        MANUAL_HOLD: "Manual hold",
        FULFILLMENT: "Fulfillment allocation",
      },
      qualityReasonLabels: {
        PASSED_SPECIFICATION: "Passed specification check",
        DAMAGED_OR_CONTAMINATED: "Damaged or contaminated",
        SPEC_DEVIATION_HOLD: "Specification deviation hold",
        MISSING_CERTIFICATE: "Missing certificate / COA",
        SUPERVISOR_REEVALUATION: "Supervisor re-evaluation",
      },
      inspectionsTab: {
        cardTitle: "Receipt quality inspection queue (quarantine)",
        emptyTitle: "No quality inspections queued",
        emptyBody: "Stock acceptances posted into Quality Inspection appear here automatically for release or block disposition.",
        colInspectionRef: "Inspection ref & source",
        colSourceLot: "Item, quarantine zone & lot",
        colQuantities: "Quantity breakdown (pending / released / blocked)",
        colStatusAction: "Status & Follow-Up",
        openItemButton: "Open stock detail & dispose",
        releasedPrefix: "Released",
        blockedPrefix: "Blocked",
        pendingPrefix: "Pending",
      },
      detailSheet: {
        sectionTitle: "Where it is",
        loadingDetail: "Loading location balances, lots, inspections, and reservations...",
        selectPrompt: "Select any item row above to inspect locations, lots, quality dispositions, and stock reservations.",
        reconciledBadge: "Reconciled",
        unreconciledBadge: "Reconciliation attention needed",
        lotPolicyPrefix: "Lot policy",
        metricTotalValued: "On hand",
        metricUnrestricted: "Free to use",
        metricQualityInspection: "In inspection",
        metricBlocked: "Blocked",
        metricReserved: "Reserved",
        metricAvailable: "Available to sell",
        subTabOperations: "Locations, lots & operations",
        subTabTimeline: "State & movement timeline",
        balancesTitle: "Balances by location, lot & status",
        emptyBalances: "No location balance rows recorded for this item yet.",
        colLocationZone: "Warehouse & location (zone)",
        colLotExpiry: "Lot number & expiry",
        colStockStatus: "Stock status",
        colOnHandReservedAvailable: "On-Hand · reserved · available",
        operationsTitle: "Inventory & quality operations",
        qualityReadOnlyNotice:
          "Quality read-only mode: you can manage warehouse operations but do not have quality-inspection rights, keeping release and hold actions locked.",
        warehouseManageReadOnlyNotice:
          "Read-only mode: you do not have inventory-management rights in this entity to transfer stock, reserve inventory, or create locations.",
        dispositionCardTitle: "Record quality inspection disposition",
        inspectionSelectLabel: "Queued inspection record",
        releaseQtyLabel: "Release qty to unrestricted",
        releaseLocationLabel: "Release storage location",
        blockQtyLabel: "Block qty",
        blockLocationLabel: "Blocked hold location",
        reasonCodeLabel: "Quality reason code",
        evidenceRefLabel: "COA / evidence ref (optional)",
        notesLabel: "Disposition / movement notes (optional)",
        submitDispositionBusy: "Recording Disposition...",
        submitDispositionButton: "Record quality disposition",
        dispositionSuccessPrefix: "Quality disposition recorded via movement",
        invalidDispositionQtyError: "Enter a non-negative release and/or block quantity greater than zero.",
        invalidPositiveQtyError: "Enter a positive quantity greater than zero.",
        noPendingInspections: "No pending quarantine inspections exist on this item.",
        transferCardTitle: "Intra-Warehouse location transfer (carrying value preserved)",
        sourceBalanceLabel: "Source location balance",
        emptyMovableBalancesOption: "No stocked location balances available",
        targetLocationLabel: "Target location (same warehouse)",
        emptyTransferTargetOption: "No compatible target location in warehouse",
        transferQtyLabel: "Transfer quantity",
        postingDateLabel: "Posting date",
        submitTransferBusy: "Transferring Stock...",
        submitTransferButton: "Transfer location",
        transferSuccessPrefix: "Stock transferred via movement",
        statusTransitionCardTitle: "Manual stock hold / unblock (quality)",
        fromStatusLabel: "From status",
        toStatusLabel: "To status",
        fromLocationLabel: "Source location",
        toLocationLabel: "Target location",
        statusQtyLabel: "Transition quantity",
        submitStatusBusy: "Applying Status Change...",
        submitStatusButton: "Apply status transition",
        statusSuccessPrefix: "Stock status updated via movement",
        reservationCardTitle: "Create explicit stock reservation",
        resLocationLabel: "Unrestricted location",
        emptyReserveBalanceOption: "No unrestricted stock available to reserve",
        resLotLabel: "Lot (if applicable)",
        resSourceTypeLabel: "Source type",
        resSourceDocLabel: "Source document ref",
        resQtyLabel: "Reserve quantity",
        resNotesLabel: "Reservation notes (optional)",
        submitReserveBusy: "Reserving Stock...",
        submitReserveButton: "Commit stock reservation",
        reserveSuccessPrefix: "Reservation created:",
        reservationsTableTitle: "Active reservations & release history",
        emptyReservations: "No reservations recorded for this item yet.",
        releaseQtyPlaceholder: "Blank = full remaining",
        releaseButton: "Release qty",
        releaseAllButton: "Release all",
        releaseBusy: "Releasing...",
        colResRef: "Reservation ref & date",
        colResSource: "Source & location / lot",
        colResQty: "Reserved · released · remaining",
        colResStatus: "Status & actions",
        warehouseToggleLabel: "Warehouses & locations",
        warehouseCodeLabel: "Warehouse code",
        warehouseNameLabel: "Warehouse name",
        createWarehouseButton: "Add warehouse",
        warehouseSelectLabel: "Warehouse",
        locationCodeLabel: "Location code",
        locationNameLabel: "Location name",
        zoneTypeLabel: "Location zone",
        defaultReceivingLabel: "Default receiving zone",
        createLocationButton: "Save new location",
        createBusy: "Saving...",
        warehouseCreatedMsg: "Created warehouse:",
        locationCreatedMsg: "Created warehouse location:",
        timelineTitle: "Location, quality & valuation timeline",
        emptyTimeline: "No stock movement lines recorded for this item yet.",
        colTimelineRef: "Movement ref & date",
        colTimelineLocationLot: "Location, zone & lot",
        colTimelineDelta: "Status & quantity delta",
        colTimelineCost: "Unit cost · valuation delta",
        issueCardTitle: "Operational stock issue",
        issueHint:
          "Issue unreserved unrestricted stock at current entity moving-average unit cost.",
        issueSourceLabel: "Issue reference",
        issueLocationLabel: "Location & lot balance",
        issueQtyLabel: "Issue quantity",
        issueNotesLabel: "Issue notes",
        issueSubmitButton: "Post operational issue",
        issueSubmitBusy: "Posting issue...",
        issueSuccessPrefix: "Operational issue posted:",
        issueLotSelectLabel: "Lot",
        noLotOption: "No lot",
        emptyIssueBalanceOption: "No unreserved unrestricted stock balance available to issue.",
      },
      errors: {
        od10_insufficient_available_stock:
          "Operation rejected: insufficient unreserved unrestricted stock available.",
        od10_negative_stock_forbidden:
          "Negative stock is not allowed on any location balance or entity position.",
        od10_restricted_stock_not_reservable:
          "Only unrestricted stock may be reserved for fulfillment.",
        pending_receipt_inspection_location_locked:
          "Quarantine stock is locked by an open receipt inspection; use Quality Disposition to release or block.",
        location_zone_mismatch:
          "Target location zone is incompatible with the selected stock status.",
        disposition_exceeds_pending_quantity:
          "Release plus block quantity exceeds the inspection's remaining pending quantity.",
        duplicate_warehouse_code: "Warehouse code already exists in this legal company.",
        duplicate_location_code: "Location code already exists in this legal company.",
        duplicate_disposition_idempotency_conflict:
          "This quality disposition was already submitted with different content.",
        duplicate_reservation_idempotency_conflict:
          "This reservation was already submitted with different content.",
        duplicate_movement_idempotency_conflict:
          "This stock movement was already submitted with different content.",
        insufficient_entity_permission:
          "Your active role grants do not permit performing this action in this legal entity.",
        period_closed:
          "The fiscal period for this posting date is CLOSED.",
      },
    },
    payables: {
      pageTitle: "Accounts payable, Three-Way match & price difference",
      backToOverview: "Company overview",
      loadErrorTitle: "Unable to load company accounts payable workspace",
      retryButton: "Reload AP data",
      accessDeniedTitle: "Accounts payable access denied",
      accessDeniedBody:
        "Your access in this legal entity does not include reading or managing supplier bills.",
      readOnlyBanner:
        "Read-only mode: you can view supplier bills but cannot edit, approve variances, or post to the ledger.",
      od03GovernanceTitle: "Active Three-Way match & bill type policy",
      od03GovernanceBody:
        "Automatic price, quantity, and balance-difference tolerances are zero (exact match). Quantity overbilling and header balance differences block posting; price differences require independent approval and are apportioned over remaining stock coverage (1300 Inventory) and purchase price variance (5200).",
      od08GovernanceBody:
        "Only PO-backed supplier bills are active. Non-PO expense and supplier advance bills are blocked until the policy is approved.",
      od07TaxDisclaimer:
        "Indonesian PPN Input & PPh 23 tax rules are configurable; ensure Faktur Pajak and counterparty NPWP are verified before filing.",
      tabListLabel: "Accounts payable views",
      tabs: {
        bills: "Supplier bills",
        grniQueue: "Open accrual queue",
        subledger: "AP subledger & journals",
        policyTax: "Match & tax policy",
      },
      stats: {
        openPayableLiability: "Open AP liability",
        openGrniPool: "Accruals awaiting billing",
        pendingApprovalBills: "Pending 4-Eyes approval",
        blockedPayables: "Payment-blocked items",
      },
      refreshButton: "Refresh",
      newBillButton: "New supplier bill",
      filterSearchLabel: "Search bill, vendor invoice, PO, or supplier",
      filterSearchPlaceholder: "Search BILL / INV / PO / Supplier...",
      billsCardTitle: "Supplier bills & three-way match",
      emptyBillsTitle: "No supplier bills recorded",
      emptyBillsBody:
        "Create a supplier bill draft from the Open accrual queue tab to match the purchase order, valued receipt, and vendor invoice.",
      grniQueueCardTitle: "Open accrual lines ready to bill",
      emptyGrniTitle: "All receipts billed",
      emptyGrniBody:
        "No open received, not yet billed accrual lines remain for this company.",
      subledgerCardTitle: "Accounts payable subledger & valuation revaluations",
      emptyPayablesTitle: "No open payable items yet",
      emptyPayablesBody: "AP subledger liabilities appear when an approved supplier bill is posted.",
      priceAdjustmentsTitle: "Invoice price adjustments & Stock-Coverage apportionment",
      emptyPriceAdjustments: "No invoice price adjustments have posted in this company yet.",
      policySectionTitle: "Active three-way match policy",
      exactMatchPolicyLabel: "Exact three-way match",
      taxTableTitle: "Active supplier tax codes",
      createBillAction: "Bill this receipt",
      composer: {
        titleNew: "Draft & preview supplier bill (Three-Way match)",
        titleEditPrefix: "Edit supplier bill draft",
        cancelButton: "Close composer",
        poSelectLabel: "Purchase order & supplier",
        emptyPoOption: "Select PO with open accrual...",
        accrualLineSelectLabel: "Receipt accrual line",
        emptyAccrualOption: "Select accrual line...",
        billTypeLabel: "Bill scope",
        vendorInvoiceLabel: "Vendor invoice number",
        taxInvoiceLabel: "Tax invoice / faktur pajak (optional)",
        withholdingSlipLabel: "Bukti potong PPh ref (optional)",
        invoiceDateLabel: "Invoice date",
        dueDateLabel: "Due date",
        postingDateLabel: "ledger preview posting date",
        declaredGrossLabel: "Vendor declared gross amount (IDR)",
        syncComputedGrossButton: "Sync computed gross",
        billedQtyLabel: "Billed qty (base)",
        invoiceUnitPriceLabel: "Invoice unit price (IDR)",
        ppnCodeLabel: "Input VAT (PPN)",
        pphCodeLabel: "Withholding (PPh 23)",
        noneOption: "No withholding",
        selectOptionPlaceholder: "Select tax code...",
        notesLabel: "Bill notes",
        previewButton: "Run live 3-Way match preview",
        previewBusy: "Computing match...",
        saveDraftButton: "Save supplier bill draft",
        updateDraftButton: "Update supplier bill draft",
        saveBusy: "Saving...",
        previewTitle: "Three-Way match preview & Stock-Coverage split",
        comparisonTitle: "Line comparison: PO · open accrual · supplier bill",
        colOrderedAcceptedOpen: "PO · unbilled remainder · stock",
        colBilledPrice: "Billed qty & price",
        colVarianceSplit: "Variance & 1300/5200 split",
        colTaxes: "PPN / PPh 23 taxes",
        journalPreviewTitle: "ledger posting preview",
        colJournalSide: "Side",
        colJournalAccount: "ledger account",
        colJournalAmount: "Amount (IDR)",
        sideDebit: "Debit",
        sideCredit: "Credit",
        coveredStockLabel: "Covered stock share (to inventory 1300)",
        uncoveredPpvLabel: "Uncovered issued share (to PPV 5200)",
        projectedCostLabel: "Projected new moving avg",
        bdDiffLabel: "Balance diff (BD)",
        netApLabel: "Net AP payable (2100)",
        stalePreviewNotice: "Inputs changed. Run preview again before saving or posting.",
      },
      detail: {
        sectionTitle: "Supplier bill detail, audit evaluations & AP controls",
        closeButton: "Close detail",
        headerRef: "Bill & type",
        headerVendor: "Supplier & schedule",
        headerDates: "Invoice / due date",
        headerMatchStatus: "3-Way match status",
        headerPaymentBlock: "Payment block status",
        headerTotals: "Financial totals (IDR)",
        colAction: "Action",
        openDetailButton: "Open detail",
        activeDetailButton: "Detail open",
        colLineVarianceOutcome: "Variance & match result",
        editDraftButton: "Edit draft",
        blockingReasonsTitle: "Three-way match blocking reasons",
        linesTitle: "Billed lines & match results",
        adjustmentsTitle: "Stock coverage split & pool revaluations",
        taxesTitle: "Tax determinations",
        evaluationsTitle: "Three-way match evaluation audit trail",
        submitButton: "Submit for 4-Eyes approval",
        submitBusy: "Submitting...",
        approveButton: "Approve bill",
        rejectButton: "Reject to draft",
        decideBusy: "Recording decision...",
        approveVarianceCheckbox: "Confirm a second approver approved the unit price variance against the receipt cost",
        applyBlockCheckbox: "Hold payment when posted",
        decisionReasonLabel: "Approval decision reason",
        decisionReasonPlaceholder: "e.g. Price increase verified against supplier addendum",
        blockReasonLabel: "Payment block reason",
        sodSelfApprovalNotice:
          "Segregation of duties: the bill submitter cannot approve or reject their own submission.",
        postSectionTitle: "AP, inventory & ledger posting",
        postingDateLabel: "ledger posting date",
        postButton: "Review bill posting",
        postConfirmButton: "Post permanently",
        postCancelButton: "Cancel",
        postWarning: "Posting records this bill in payables and the general ledger and may adjust inventory value. Once posted, the bill cannot be edited.",
        postBusy: "Posting...",
        blockControlTitle: "Payable payment hold / release control",
        holdPaymentButton: "Hold payment",
        releasePaymentButton: "Release payment block",
        blockBusy: "Updating...",
        blockActionReasonLabel: "Hold / release reason",
        noPermSubmitHint: "Requires supplier-bill management rights to submit drafts.",
        noPermApproveHint: "Requires independent approval authority to approve or reject.",
        noPermPostHint: "Requires bill-posting rights to post supplier bills to payables and the ledger.",
        defaultApproveReason: "Approved after 3-way match verification",
        defaultRejectReason: "Returned to draft for revision",
        defaultManualHoldReason: "Manual hold upon approval",
        defaultBlockHoldReason: "Payment placed on hold pending verification",
        defaultReleaseReason: "Verification completed; payment hold released",
      },
      micro: {
        unbilledGrniShort: "Unbilled remainder",
        poolOnHandShort: "Pool on-hand",
        onHandBeforeBillShort: "On-hand before bill",
        coveredShort: "Covered",
        uncoveredShort: "Uncovered",
        inv1300Short: "1300 Inv",
        ppv5200Short: "5200 PPV",
        openShort: "Open",
        dueShort: "Due",
        invShort: "Inv",
        whtShort: "WHT",
        varShort: "Var",
        netShort: "Net",
        macShort: "MAC",
        ppToleranceShort: "Price tolerance",
        dqToleranceShort: "Quantity tolerance",
        bdLimitShort: "Balance difference limit",
        priceShort: "Price",
        qtyShort: "Qty",
        balanceShort: "Balance",
        effectiveShort: "Eff.",
      },
      evaluationStageLabels: {
        DRAFT_PREVIEW: "Draft preview",
        SUBMIT: "Submit",
        POST_COMMIT: "ledger post",
      },
      billStatusLabels: {
        DRAFT: "Draft",
        PENDING_APPROVAL: "Pending approval",
        APPROVED: "Approved (ready to post)",
        POSTED: "Posted",
        CANCELLED: "Cancelled",
      },
      matchStatusLabels: {
        MATCHED: "Exact match",
        WITHIN_TOLERANCE: "Within tolerance",
        APPROVAL_REQUIRED: "Approval required",
        POSTING_BLOCKED: "Posting blocked",
      },
      dimensionOutcomeLabels: {
        MATCHED: "Matched",
        WITHIN_TOLERANCE: "Within tolerance",
        VARIANCE_APPROVAL_REQUIRED: "Approval required",
        BLOCKED: "Blocked",
      },
      paymentBlockLabels: {
        NONE: "Payable / clear",
        PAYMENT_BLOCKED: "Payment blocked",
        RELEASED: "Released",
      },
      payableStatusLabels: {
        OPEN: "Open",
        PARTIALLY_PAID: "Partially paid",
        PAID: "Paid",
        REVERSED: "Reversed",
      },
      taxRoleLabels: {
        PPN_INPUT: "PPN input",
        PPH_WITHHOLDING: "PPh withholding",
      },
      taxFamilyLabels: {
        PPN: "PPN",
        PPH: "PPh",
      },
      errors: {
        od03_unreviewed_tolerance_policy_blocked:
          "Non-zero automatic price, quantity, and balance-difference tolerances are blocked until the matching policy is reviewed.",
        od08_non_po_bill_not_supported:
          "Non-PO and supplier advance bills are rejected until the bill type policy is approved.",
        self_approval_forbidden:
          "Segregation of duties forbids approving your own submission.",
        variance_approval_acknowledgement_required:
          "Confirm the price variance approval acknowledgement checkbox before approving or posting.",
        bill_must_be_approved_before_post:
          "Supplier bill must be independently approved before posting into AP & GL.",
        three_way_match_blocked:
          "Three-way match blocked posting (check quantity overbilling, header balance difference, tax NPWP, or inventory carrying-value floor).",
        overbilling_blocked:
          "Billed quantity exceeds the remaining received, not yet billed quantity.",
        posting_blocked:
          "Bill match status is POSTING_BLOCKED and cannot be posted.",
        od04_valuation_floor_breached:
          "Negative price variance adjustment is blocked because it would drive inventory carrying value to zero or negative.",
        od04_anomalous_valuation_pool_blocked:
          "Stock valuation needs review before this bill can post.",
        counterparty_npwp_required_for_rate:
          "This tax rule requires the business partner’s NPWP.",
        four_eyes_self_approval_forbidden:
          "Independent approval is required: you cannot approve or post a bill you submitted yourself.",
        bill_lines_required:
          "The bill needs at least one matched receipt line.",
        duplicate_accrual_line_in_bill:
          "The same receipt line cannot appear more than once on one bill.",
        invalid_bill_line_values:
          "Bill lines require positive quantity, unit price, and net amount.",
        dq_exceeds_unbilled_accepted_capacity:
          "A quantity difference blocks posting.",
        bd_header_difference_blocked:
          "A header balance difference blocks posting.",
        ppn_tax_blocked:
          "The PPN tax code is invalid or not ready for use.",
        pph_withholding_blocked:
          "The PPh withholding tax code is invalid or not ready for use.",
        withholding_exceeds_gross_bill:
          "Net payable after withholding tax must remain positive.",
        account_not_postable:
          "The target account must be active and postable.",
        duplicate_supplier_invoice_number:
          "This supplier invoice number already exists for the selected supplier in this legal entity.",
        period_closed:
          "The fiscal period on the selected posting date is closed or locked.",
        insufficient_entity_permission:
          "Your active role grants do not permit performing this AP action in this legal entity.",
      },
      matchReasonDetails: {
        duplicate_accrual_line_in_bill:
          "The receipt line for item {item} cannot appear more than once on one bill.",
        invalid_bill_line_values:
          "Line {line} ({item}) requires positive quantity, unit price, and net amount.",
        dq_exceeds_unbilled_accepted_capacity:
          "A quantity difference blocks posting: line {line} ({item}) bills {billed} while only {remaining} of unbilled accepted capacity remains.",
        bd_header_difference_blocked:
          "A header balance difference blocks posting: declared gross ({declared}) differs from the computed subtotal plus PPN ({computed}) by {difference}.",
        ppn_tax_blocked:
          "The PPN tax code on line {line} is invalid or not ready for use.",
        pph_withholding_blocked:
          "The PPh withholding tax code on line {line} is invalid or not ready for use.",
        account_not_postable:
          "Account {account} ({purpose}) must be active and postable.",
        period_closed:
          "Fiscal period {period} is {status} and rejects new postings.",
        od04_valuation_floor_breached:
          "A negative price adjustment of {adjustment} would reduce the carrying value ({carrying}) on {quantity} units to zero or negative.",
        od04_anomalous_valuation_pool_blocked:
          "Stock valuation needs review: quantity {quantity}, carrying value {value}.",
      },
    },
    returns: {
      pageTitle: "Supplier returns, replacements & credits",
      lead: "Handle unvalued dock rejections, valued unbilled returns, and post-bill supplier returns under independent approval control and supplier return and tax rules.",
      backToOverview: "Back to overview",
      loadErrorTitle: "Failed to load supplier returns module",
      retryButton: "Retry",
      refreshButton: "Refresh",
      readOnlyBanner:
        "Read-only mode: your role in this entity is view-only; draft creation, approvals, execution, and replacement receiving are disabled.",
      od05PolicyBanner:
        "Dock rejections and unbilled acceptances support replacement (RPA) without a second invoice; returns after the supplier bill is posted require an AP Supplier Credit Note and are blocked for direct replacement or already paid bills.",
      od07PolicyBanner:
        "Billed returns subject to PPN require a Tax Return Note Number (Nota Retur) before submission or execution. VAT reversal credits 1410 PPN Input; lines with PPh withholding are blocked pending manual adjustment.",
      matrixToggleShow: "Show return rules",
      matrixToggleHide: "Hide return rules",
      matrixTitle: "Supplier return rules",
      colMatrixCase: "Return case",
      colMatrixResolution: "Resolution",
      colMatrixPrecondition: "Precondition",
      colMatrixEffect: "Stock, accrual & ledger effect",
      colMatrixDisposition: "Disposition",
      stats: {
        pendingApprovalCount: "Pending approval",
        openReplacementCount: "Open replacements (RPA)",
        unbilledGrniReversedTotal: "Accrual reversal total",
        supplierCreditNotesTotal: "AP supplier credits",
      },
      tabListLabel: "Supplier returns ledger views",
      tabs: {
        queued: "Queued return sources",
        returns: "Return authorizations (SRN)",
        replacements: "Replacements (RPA)",
        credits: "Supplier credit notes (SCN)",
      },
      subQueues: {
        m1Unvalued: "Unvalued dock rejections",
        m2Unbilled: "Valued unbilled receipts",
        m3Billed: "Posted AP invoices",
      },
      prepareReturnButton: "Prepare return",
      receiveReplacementButton: "Receive replacement",
      openDetailButton: "Open detail",
      activeDetailButton: "Viewing",
      creditedShort: "Credited",
      replacementBadgeShort: "Replacement",
      kpiUnits: {
        rpaShort: "RPA",
        unitShort: "units",
      },
      micro: {
        qtyShort: "qty",
        invShort: "Inventory",
        creditShort: "Credit",
        delivShort: "Deliv",
        accShort: "Accepted",
        apDeltaShort: "AP delta",
        billShort: "Bill",
        payableShort: "Payable",
        baseShort: "Base",
        grniShort: "accrual",
        poolShort: "Pool",
        grniOpenShort: "Open accrual remainder",
        dockCustodyLabel: "Dock custody",
      },
      matrixRulesByCode: {
        M1: {
          label: "Rejected at dock",
          resolution: "Replacement only (RPA) / close without replacement",
          precondition: "Rejected at the dock inspection (unvalued custody)",
          effect: "No ledger, inventory or accrual entries; optional replacement authorisation (Rp 0 bill delta)",
        },
        M2: {
          label: "Unbilled stock return",
          resolution: "Close without replacement / replacement only (RPA)",
          precondition: "Open unbilled receipts, unreserved stock, open period, approved by a second person",
          effect: "Stock decreases with accrual and price variance adjustments, plus optional replacement authorisation",
        },
        M3: {
          label: "Supplier credit note",
          resolution: "AP supplier credit note (SCN)",
          precondition: "Unpaid posted bill, zero WHT, credit note if vatable, approved by a second person",
          effect: "Credit 1300 Inventory + SCN Credit + Debit 2100 AP + Credit 1410 VAT +/- 5200 PPV",
        },
        M4: {
          label: "Replacement after billing",
          resolution: "Replacement only (RPA)",
          precondition: "Return references an already POSTED supplier bill",
          effect: "Blocked by the return policy; a supplier credit note is required instead",
        },
        M5: {
          label: "Paid or partly paid bill",
          resolution: "AP supplier credit note (SCN)",
          precondition: "Referenced supplier bill already has partial or full settlement",
          effect: "Blocked because the bill is paid or partly paid; a separate cash-refund settlement is required",
        },
        M6: {
          label: "Bill with withholding tax",
          resolution: "AP supplier credit note (SCN)",
          precondition: "Referenced supplier bill line carries PPh withholding tax",
          effect: "Blocked under the tax rules until a withholding reversal procedure is defined",
        },
        M7: {
          label: "Closed or locked period",
          resolution: "Any mode (valued return)",
          precondition: "Target posting fiscal period is CLOSED or LOCKED",
          effect: "Posting requires an open period. Choose a posting date in an open period.",
        },
      },
      paidAmountShort: "Paid",
      emptyUnvaluedTitle: "No open unvalued dock rejections",
      emptyUnvaluedBody: "Dock-rejected units with remaining unreturned capacity appear here.",
      emptyUnbilledTitle: "No open unbilled lines",
      emptyUnbilledBody: "Valued stock acceptances with remaining unbilled balance and returnable stock appear here.",
      emptyBilledTitle: "No posted billed invoice lines",
      emptyBilledBody: "Posted AP supplier invoice lines eligible for credit notes or blocked because they are paid or carry withholding appear here.",
      emptyReturnsTitle: "No supplier return authorizations yet",
      emptyReturnsBody: "Select a queued source line above to compose a supplier return.",
      emptyReplacementsTitle: "No replacement authorizations (RPA) issued",
      emptyReplacementsBody: "RPAs issue automatically when returns execute with replacement-only resolution.",
      emptyCreditsTitle: "No supplier credit notes (SCN) posted",
      emptyCreditsBody: "SCN-YYYY-NNNNN credit note records post when AP credit note returns execute.",
      colSourceDoc: "Source document",
      colItemAndPo: "Item & PO",
      colQtyEligible: "Qty & eligible remaining",
      colUnitCostPrice: "Unit cost / price",
      colMatrixState: "Return eligibility",
      colAction: "Action",
      colReturnNumber: "Return ref & date",
      colCaseAndMode: "Case & resolution mode",
      colAmounts: "Valuation impact (inventory / accrual / credit)",
      colStatus: "Status & actors",
      colRpaNumber: "RPA number & return",
      colRpaEntitlement: "Replacement entitlement",
      colRpaCost: "Authorized unit cost",
      colCreditNumber: "Credit note & bill",
      colNotaRetur: "Tax nota retur",
      colCreditBreakdown: "Credit breakdown (base / PPN / total / PPV)",
      colPostedRefs: "ledger journal & stock movement",
      composer: {
        title: "Supplier return composer & live impact preview",
        closeButton: "Close composer",
        sourceSummaryLabel: "Selected source",
        caseTypeLabel: "Return case type",
        resolutionModeLabel: "Resolution mode",
        returnDateLabel: "Return date",
        reasonCodeLabel: "Return reason",
        carrierRefLabel: "Carrier / dispatch tracking ref",
        carrierRefPlaceholder: "e.g. TRK-JKT-001",
        taxReturnNoteLabel: "Tax return note number / nota retur",
        taxReturnNotePlaceholder: "e.g. NR-2026-0001",
        taxReturnNoteHint: "Mandatory for billed returns subject to PPN.",
        notesLabel: "Return notes",
        notesPlaceholder: "Inspection remarks or dispatch instructions",
        lineQtyLabel: "Return quantity (base unit)",
        stockLocationLabel: "Source stock location & status",
        noLocationNeeded: "Physical dock custody rejection — does not deduct valued book inventory.",
        lineNotesLabel: "Line notes",
        previewButton: "Preview ledger & policy impact",
        previewBusy: "Evaluating Preview...",
        saveDraftButton: "Save return draft",
        saveDraftBusy: "Saving Draft...",
        updateDraftButton: "Update draft",
        previewTitle: "Matrix evaluation & live ledger journal preview",
        previewBlockedLabel: "Policy blocked",
        previewSupportedLabel: "Eligible / supported",
        previewBlockedGlNotice:
          "Journal entry preview is suppressed while return policy or tax rules block this scenario.",
        previewZeroGlNotice:
          "No journal entries to preview for this combination.",
        previewPeriodOpen: "Fiscal period open",
        previewPeriodClosed: "Fiscal period closed",
        previewInventoryCredit: "Inventory credit (1300)",
        previewGrniReversal: "Accrual reversal",
        previewCreditSubtotal: "Credit subtotal (base)",
        previewPpnReversal: "PPN input reversal (1410)",
        previewCreditTotal: "Total credit note",
        previewPpvDifference: "MAC variance / PPV (5200)",
        journalPreviewTitle: "Balanced ledger entry preview",
        colDebit: "Debit",
        colCredit: "Credit",
      },
      replacementModal: {
        title: "Receive replacement against RPA entitlement",
        subtitle: "Record the arrival of replacement goods within the remaining RPA quota. When stock is accepted, the approved unit cost is used.",
        remainingEntitlementLabel: "Remaining open replacement entitlement",
        commercialPriceNote: "Commercial Incremental Unit Price: Rp 0 (Replacement — no second supplier invoice)",
        authorizedCostLabel: "Authorized inventory unit cost",
        receivedQtyLabel: "Delivered quantity (base unit)",
        receivedDateLabel: "Arrival date",
        deliveryNoteLabel: "Replacement delivery note number",
        deliveryNotePlaceholder: "e.g. SJ-RPA-2026-01",
        stationLabel: "Receiving station",
        stationPlaceholder: "Dock A — replacement",
        vehicleRefLabel: "Vehicle / seal ref (optional)",
        notesLabel: "Arrival notes (optional)",
        flagInspectionLabel: "Flag replacement arrival for dock quality inspection",
        submitButton: "Record replacement arrival (GRN)",
        submitBusy: "Recording Replacement...",
        cancelButton: "Cancel",
      },
      detail: {
        selectPromptTitle: "Select a supplier return authorization",
        selectPromptBody:
          "Click any SRN row under Return Authorizations or save a new draft to inspect lineage, independent approval, and execution.",
        closeSheet: "Close sheet",
        headerReturnNumber: "Return ref & draft",
        headerSourceChain: "Originating document chain",
        headerSupplier: "Supplier & nota retur",
        headerCaseResolution: "Case & resolution mode",
        lineageTitle: "Linked downstream & upstream references",
        linesTitle: "Return lines & source stock allocation",
        colItem: "Item",
        colQty: "Return qty",
        colInvGrni: "Inventory / accrual effect",
        colCreditPpnPpv: "AP credit / PPN / PPV",
        colSourceBucket: "Source location & status",
        taxDeterminationsTitle: "Indonesian tax reversal determinations",
        taxBaseLabel: "Reversal taxable base",
        taxAmountLabel: "PPN input reversal (1410)",
        creditNoteSummaryTitle: "Recorded AP supplier credit note",
        replacementLinksTitle: "Issued replacement authorizations (RPA)",
        livePreviewTitle: "Execution impact preview",
        submitButton: "Submit for approval",
        submitBusy: "Submitting...",
        decisionTitle: "Independent approval decision",
        decisionReasonLabel: "Approval / rejection reason",
        approveButton: "Approve return",
        rejectButton: "Reject / return to draft",
        decisionBusy: "Recording Decision...",
        sodHint: "Segregation of duties: the submitter cannot approve or reject their own return submission.",
        executeTitle: "Execute return across stock, accrual, credit note & ledger",
        postingDateLabel: "Execution / ledger posting date",
        executeButton: "Execute supplier return",
        executeBusy: "Executing...",
        noPermManageHint:
          "Requires receiving, inventory, or supplier-bill management rights in this legal entity to submit.",
        noPermApproveHint:
          "Requires independent approval authority to decide.",
        noPermExecuteHint:
          "Requires execution rights in this legal entity to accept stock, manage inventory, or post bills.",
        defaultApproveReason: "Return verified and approved against supporting documents",
        defaultRejectReason: "Returned to draft for quantity or nota retur correction",
      },
      caseTypeLabels: {
        UNVALUED_DOCK_REJECTION: "Rejected at dock",
        VALUED_UNBILLED_RETURN: "Unbilled stock return",
        VALUED_BILLED_RETURN: "Billed stock return",
        "VALUED_*": "Valued Returns",
      },
      resolutionModeLabels: {
        CLOSE_WITHOUT_REPLACEMENT: "Close without replacement",
        REPLACEMENT_ONLY: "Replacement only (RPA)",
        AP_CREDIT_NOTE: "AP supplier credit note (SCN)",
      },
      statusLabels: {
        DRAFT: "Draft",
        PENDING_APPROVAL: "Pending approval",
        APPROVED: "Approved (ready to execute)",
        EXECUTED: "Executed",
        CANCELLED: "Cancelled",
      },
      dispositionLabels: {
        SUPPORTED: "Supported",
        BLOCKED_POLICY_OD05: "Blocked by return policy",
        BLOCKED_POLICY_OD07: "Blocked by tax rules",
        BLOCKED_CLOSED_PERIOD: "Period closed",
      },
      rpaStatusLabels: {
        ACTIVE: "Open (awaiting replacement)",
        PARTIALLY_RECEIVED: "Partially received",
        FULFILLED: "Fulfilled",
        CANCELLED: "Cancelled",
      },
      reasonCodeLabels: {
        DAMAGED_OR_DEFECTIVE: "Damaged or defective",
        WRONG_ITEM_OR_SPEC: "Wrong item or specification",
        OVERDELIVERY_RETURN: "Overdelivery return",
        EXPIRED_OR_SHORT_SHELF_LIFE: "Expired or short shelf life",
        COMMERCIAL_AGREEMENT_RETURN: "Commercial agreement return",
      },
      errors: {
        od05_billed_replacement_policy_blocked:
          "Replacement after billing is blocked. Use an AP Supplier Credit Note (SCN) instead.",
        od05_paid_bill_return_policy_blocked:
          "Automated supplier returns are blocked on paid or partly paid bills.",
        od07_withholding_return_reversal_blocked:
          "Automated supplier credit note reversal is blocked where PPh withholding tax was posted.",
        od07_nota_retur_required:
          "A Tax Return Note Number (Nota Retur) is required before submitting or executing a billed return subject to PPN.",
        self_approval_forbidden:
          "Segregation of duties forbids approving your own submission.",
        period_closed:
          "The accounting period for the selected posting or execution date is closed.",
        replacement_entitlement_exceeded:
          "Replacement delivery quantity exceeds the remaining open entitlement on this RPA authorization.",
        return_quantity_exceeds_eligible:
          "Requested return quantity exceeds remaining eligible source or available unreserved stock.",
        od04_valuation_floor_breached:
          "The return is blocked because it would leave remaining stock at zero or negative carrying value.",
        insufficient_entity_permission:
          "Your active role grants do not permit performing this supplier return action in this legal entity.",
      },
    },
    payments: {
      pageTitle: "Supplier payments, outbound clearing & bank reconciliation",
      lead: "Two-stage AP settlement: draft proposals & simulated payment files (no ledger/AP effect), release by a second approver into outbound clearing, and bank statement matching to cash.",
      backToOverview: "Back to overview",
      openPayablesLink: "Open AP ledger",
      loadErrorTitle: "Failed to load payments and banking ledger",
      retryButton: "Retry loading",
      refreshButton: "Refresh",
      readOnlyBanner: "Read-only mode: your company role permits inspecting payments and bank reconciliation, but proposals, releases, imports, and matches require active AP/Finance permissions.",
      od06PolicyBanner: "Simulated payment instruction files never initiate transfers or post to the ledger or payables; release into Outbound Clearing requires independent authorization and an explicit release reference.",
      policyToggleShow: "Show clearing controls",
      policyToggleHide: "Hide controls",
      policyStagesTitle: "Two-Stage settlement & outbound clearing (1120) lifecycle",
      statsAriaLabel: "Settlement and bank clearing summary",
      preparedByPrefix: "Prepared:",
      releasedByPrefix: "Released:",
      clearingOpenShort: "1120 Open:",
      settledShort: "Settled:",
      paidShort: "Paid:",
      openShort: "Open:",
      glCashPrefix: "ledger cash:",
      glClearingPrefix: "Clearing:",
      statusActiveLabel: "Active",
      statusInactiveLabel: "Inactive",
      stageCards: {
        stage1Title: "1. Proposal & simulated file",
        stage1Body: "Allocate open payables and preview CSV instruction (0 ledger, AP open).",
        stage2Title: "2. Independent release",
        stage2Body: "Independent approver + release reference posts the payables journal to outbound clearing.",
        stage3Title: "3. Bank statement match",
        stage3Body: "Reconcile debit bank statement lines once per transaction.",
        stage4Title: "4. Reject & reversal control",
        stage4Body: "Unreconciled bank rejections reverse cleanly via linked journal, reopening supplier payables.",
      },
      stats: {
        openPayablesTotal: "Open eligible payables",
        pendingReleaseTotal: "Simulated / pending release (0 ledger)",
        outboundClearingOpen: "Open outbound clearing 1120",
        reconciledBankTotal: "Reconciled bank outflows 1110",
      },
      proofReconciled: "1120 clearing matches the subledger",
      proofMismatch: "1120 clearing variance detected",
      tabListLabel: "Supplier settlement and bank views",
      tabs: {
        payments: "Payment proposals & clearing (PAY)",
        reconciliation: "Bank statements & matching (BST / BMK)",
        accounts: "Bank accounts & 1120 proof",
      },
      composer: {
        toggleOpen: "Prepare payment proposal",
        toggleClose: "Close composer",
        title: "Supplier payment proposal composer (0 ledger while draft)",
        bankAccountLabel: "Source operating bank account",
        payableLabel: "Open eligible AP payable",
        allocatedAmountLabel: "Allocated amount (IDR)",
        beneficiaryBankLabel: "Beneficiary bank name",
        beneficiaryAccountLabel: "Beneficiary account number",
        beneficiaryHolderLabel: "Beneficiary account holder",
        paymentMethodLabel: "Payment method",
        paymentDateLabel: "Payment date",
        notesLabel: "Remittance / payment notes",
        previewTitle: "Pre-release summary confirmation",
        previewSimulationWarning: "Saving this proposal reserves open allocation capacity only — AP balances and ledger remain untouched until released by a second approver.",
        submitCreate: "Save payment proposal",
        creating: "Saving proposal...",
        noOpenPayables: "No unblocked open payables remain in this company.",
        noActiveBankAccounts: "No active bank account configured.",
      },
      tables: {
        paymentsTitle: "Supplier payments & clearing batches",
        emptyPayments: "No supplier payment proposals or clearing batches recorded yet.",
        colPaymentRef: "Reference & simulated file",
        colSupplierBank: "Supplier & beneficiary",
        colStageAmount: "Amount & open clearing 1120",
        colClearingJournal: "Status & ledger journal",
        colActions: "Action",
        openDetailCta: "Inspect / act",
        openPayablesTitle: "Eligible open accounts payable",
        emptyOpenPayables: "No open payables currently due.",
        colPayable: "Payable & supplier",
        colInvoiceDue: "Invoice & due date",
        colBalance: "Remaining open / paid",
        statementsTitle: "Imported bank statements",
        emptyStatements: "No bank statements imported yet.",
        colStatement: "Statement & reference",
        colBankTotals: "Account · debit total",
        statementLinesTitle: "Bank statement lines (reconciliation staging)",
        emptyStatementLines: "No bank statement lines staged yet.",
        colLineRef: "Bank reference & description",
        colDirectionAmt: "Direction & unmatched",
        colMatchStatus: "Match status",
        colReconcileAction: "Match",
        matchesTitle: "Posted bank payment matches (BMK)",
        emptyMatches: "No bank reconciliation matches posted yet.",
        colMatchNo: "Match no & posting date",
        colMatchedDocs: "Payment & statement line",
        colMatchGl: "Clearing journal & amount",
        colReverseAction: "Reversal",
        bankAccountsTitle: "Company bank master accounts",
        emptyBankAccounts: "No bank accounts configured.",
      },
      statementImport: {
        toggleOpen: "Import CSV statement",
        toggleClose: "Close import form",
        title: "Import CSV bank statement (fingerprint deduplication)",
        bankAccountLabel: "Target bank account",
        statementRefLabel: "Bank statement reference",
        statementDateLabel: "Statement date",
        openingBalLabel: "Opening balance (IDR)",
        closingBalLabel: "Closing balance (IDR)",
        csvLabel: "CSV Rows (ValueDate,Direction,Amount,BankReference,Counterparty,Description)",
        csvHelper: "Each line is fingerprinted so a duplicate statement import cannot double-settle payments.",
        importCta: "Import bank statement",
        importing: "Importing...",
      },
      reconcilePanel: {
        matchAction: "Reconcile line",
        targetPaymentLabel: "Released payment in outbound clearing 1120",
        postingDateLabel: "ledger posting date (1120 -> 1110)",
        matchAmountLabel: "Amount to reconcile (IDR)",
        confirmMatch: "Confirm & post journal",
        matching: "Reconciling...",
        cancelMatch: "Cancel",
        noEligiblePayments: "No Released / Partially Reconciled payments remain on this bank account.",
        reverseCta: "Reverse match",
        reversing: "Reversing...",
        reverseReasonLabel: "Reversal reason",
        defaultReverseReason: "Bank statement matching correction",
      },
      bankConfig: {
        title: "Configure operating bank account",
        accountCodeLabel: "Account code",
        bankNameLabel: "Bank name",
        branchNameLabel: "Branch",
        accountNumberLabel: "Bank account number",
        holderNameLabel: "Account holder",
        glCashLabel: "Cash & bank ledger account (1110)",
        glClearingLabel: "Outbound clearing ledger account (1120)",
        saveCta: "Save bank account",
        saving: "Saving...",
        clearingProofTitle: "Outbound clearing 1120 proof",
        glClearingBalance: "ledger account 1120 net credit balance",
        subledgerClearingBalance: "Sum of unreconciled released payments",
        discrepancyLabel: "Variance",
        glCashBalance: "Cash & bank 1110 net balance",
      },
      detail: {
        sheetLabel: "Supplier payment clearing detail",
        closeLabel: "Close payment detail sheet",
        headerPayment: "Payment & originators",
        headerBankBeneficiary: "Bank account & beneficiary",
        headerAmounts: "Total & open clearing",
        stageBannerSimulated: "Stage 1/2: File simulation performs zero fund transfers and zero ledger/AP posting until released by a second approver.",
        stageBannerReleased: "Stage 3 (outbound clearing open): journal posted; awaiting bank statement match.",
        stageBannerReconciled: "Stage 4 (Settled): Outbound Clearing 1120 cleared cleanly into Cash & Bank 1110.",
        stageBannerRejected: "Bank rejected: linked compensating journal restored open supplier payables.",
        allocationsTitle: "Payable invoice allocations",
        colPayableNo: "Payable no",
        colInvoiceNo: "Supplier invoice",
        colBefore: "Open before",
        colAllocated: "Allocated",
        colAfter: "Remaining after",
        instructionsTitle: "Simulated payment instructions (not live · no ledger effect)",
        noInstructions: "No simulated instruction file generated yet.",
        simulateFileBtn: "Generate simulated file (0 ledger)",
        simulatingFile: "Simulating...",
        simulationWarningBadge: "SIMULATED FILE · ZERO LIVE BANK TRANSFER",
        submitBtn: "Submit for release approval",
        submitting: "Submitting...",
        releaseTitle: "Authorize independent payment release",
        releaseRefLabel: "Portal / bank release reference",
        postingDateLabel: "Release ledger posting date",
        releaseBtn: "Release & post journal",
        releasing: "Releasing...",
        sodHint: "Segregation of duties: the payment preparer and submitter cannot release their own proposal.",
        noReleasePermHint: "Payments can only be released by a different user with approval or posting authority.",
        rejectTitle: "Record bank rejection",
        rejectReasonLabel: "Bank rejection reason",
        rejectBtn: "Record bank rejection & restore AP",
        rejecting: "Reversing...",
        defaultRejectReason: "Clearing bank rejected: invalid beneficiary account details",
        matchesSectionTitle: "Linked bank statement reconciliations (BMK)",
        journalLabel: "Release journal (1120)",
        reversalJournalLabel: "Reversal journal",
      },
      statusLabels: {
        DRAFT: "Draft proposal",
        PENDING_RELEASE: "Pending release (0 ledger)",
        RELEASED: "Released to clearing (1120)",
        PARTIALLY_RECONCILED: "Partially reconciled",
        RECONCILED: "Bank reconciled",
        BANK_REJECTED: "Bank rejected (reversed)",
        CANCELLED: "Cancelled",
      },
      statementLineStatusLabels: {
        UNMATCHED: "Unmatched",
        PARTIALLY_MATCHED: "Partially matched",
        MATCHED: "Matched",
        IGNORED: "Ignored",
      },
      matchStatusLabels: {
        POSTED: "Posted (1120 -> 1110)",
        REVERSED: "Reversed",
      },
      methodLabels: {
        BANK_TRANSFER_IDR: "Bank transfer (IDR)",
        CLEARING_RTGS: "SKN / RTGS clearing",
        BIFAST_IDR: "BI-FAST (IDR)",
      },
      errors: {
        four_eyes_violation:
          "Segregation of duties forbids releasing your own prepared or submitted payment.",
        release_reference_required:
          "An explicit bank or portal release reference is required before posting to Outbound Clearing.",
        payable_payment_blocked:
          "The selected supplier bill is currently blocked for payment.",
        allocation_exceeds_open_payable:
          "Allocated amount exceeds remaining open AP balance (or capacity reserved by another draft proposal).",
        duplicate_bank_statement_reference:
          "This bank statement reference was already imported for the selected bank account.",
        duplicate_bank_statement_line:
          "Duplicate statement transaction fingerprint detected — rejected to prevent double settlement.",
        payment_already_reconciled_reverse_match_first:
          "Reverse posted bank reconciliation matches before recording a bank rejection on this payment.",
        period_closed:
          "The accounting period for the selected posting date is CLOSED.",
        insufficient_entity_permission:
          "Your active role grants do not permit performing this payment or bank reconciliation action.",
      },
    },
    salesOrders: {
      pageTitle: "Sales orders",
      lead: "Create customer orders, check stock availability and tax, and send them for approval in one place.",
      backToOverview: "Company overview",
      refreshButton: "Refresh",
      readOnlyBanner:
        "Read-only mode: your account can inspect sales commitments in this legal entity, while drafting or approving requires active sales permissions.",
      od09PolicyBanner:
        "Order pricing rules: positive unit prices and quantities with discounts locked at zero; no automated credit-limit overrides; sales order numbering commits strictly after independent approval.",
      policyToggleShow: "Show order pricing rules",
      policyToggleHide: "Hide rules",
      statsAriaLabel: "Sales order commitment and queue summary metrics",
      policyCards: {
        rule1Title: "1. Customer & item eligibility",
        rule1Body: "Requires ACTIVE customer eligibility on company plus sales-allowed catalogue items and exact decimal unit conversion.",
        rule2Title: "2. Order pricing rules",
        rule2Body: "Quantities and unit prices must be positive. Discounts and automatic credit-limit overrides are not available.",
        rule3Title: "3. Stock visibility & output tax",
        rule3Body: "Reads live inventory availability without reserving stock and evaluates effective-dated output tax rules.",
        rule4Title: "4. Locked revisions & fulfillment guard",
        rule4Body: "Approval locks the version permanently; later amendments or cancellations cannot reduce reserved or dispatched quantities.",
      },
      stats: {
        approvedTotalValue: "Approved commitments",
        pendingApprovalCount: "Approval queue",
        approvedCount: "Committed sales orders",
        totalOrderedBaseQty: "Total ordered base units",
      },
      tabListLabel: "Sales orders panel navigation",
      tabs: {
        orders: "Sales orders ledger",
        editor: "Order & revision editor",
        queue: "Approval queue",
      },
      composer: {
        newDraftCta: "New sales order",
        titleCreate: "New sales order",
        titleEditDraft: "Draft sales order",
        titleEditAmendment: "Edit amendment revision draft",
        customerLabel: "Customer",
        orderDateLabel: "Order date",
        requestedDateLabel: "Requested delivery date",
        termsDaysLabel: "Payment terms (days)",
        customerRefLabel: "Customer's order number",
        customerRefPlaceholder: "PO-CUST-2026-001",
        deliveryAddressLabel: "Delivery address",
        deliveryAddressPlaceholder: "Jl. raya industri jababeka block C-12, bekasi",
        changeReasonLabel: "Revision change reason",
        changeReasonPlaceholder: "e.g., Adjusted requested delivery schedule and line 1 quantity",
        notesLabel: "Notes",
        notesPlaceholder: "Delivery instructions or commercial notes",
        od09BannerNote: "Order pricing rules active: discounts locked at Rp 0; automated credit-limit overrides disabled.",
        linesTitle: "Lines",
        addLineBtn: "Add line",
        removeLineBtn: "Remove",
        colItem: "Item",
        colUom: "Unit",
        colQty: "Quantity",
        colPrice: "Unit price (IDR)",
        colTax: "Tax",
        colTotal: "Subtotal + tax",
        colStockAvail: "Stock (base)",
        stockAvailBadge: "Avail",
        stockOnHandPrefix: "on hand",
        stockAvailablePrefix: "available",
        noTaxOption: "Tax exempt / 0%",
        subtotalLabel: "Taxable subtotal",
        taxTotalLabel: "Total output VAT",
        grandTotalLabel: "Order commitment total",
        totalBaseQtyLabel: "Total base quantity",
        saveDraftCta: "Save order draft",
        saving: "Saving...",
        resetEditorBtn: "Cancel / reset editor",
        noEligibleMaster: "No eligible active customers or sales items configured on this company.",
      },
      tables: {
        ordersTitle: "Company sales orders ledger",
        emptyOrders: "No sales orders match the current filter.",
        searchPlaceholder: "Search SO number, draft, reference, or customer...",
        statusFilterAll: "All statuses",
        colOrderDoc: "SO / draft number & date",
        colCustomerRef: "Customer & delivery address",
        colDatesTerms: "Delivery & terms",
        colRevisionAmount: "Revision & total value",
        colStatus: "Status & fulfillment",
        colAction: "Action",
        detailCta: "Details & revisions",
        queueTitle: "Independent approval queue",
        emptyQueue: "No sales order revisions are currently awaiting approval.",
        submittedByPrefix: "Submitted:",
        revPrefix: "Rev",
        baseQtyShort: "Base:",
        taxPrefix: "VAT:",
        openRevTag: "Open revision",
      },
      detail: {
        titlePrefix: "Sales order detail",
        closeLabel: "Close detail panel",
        headerCustomer: "Customer & delivery address",
        headerScheduleTerms: "Schedule, reference & terms",
        headerAmounts: "Value summary & version hash",
        refPrefix: "Cust PO:",
        termsSuffix: "days",
        requestedPrefix: "Requested:",
        subtotalPrefix: "Subtotal:",
        taxPrefix: "Output VAT:",
        hashLabel: "Version SHA-256",
        linesTitle: "Revision items & output tax",
        colLineItem: "Item & description",
        colLineQtyBase: "Qty & base conversion",
        colLinePriceTax: "Unit price & tax",
        colLineTotal: "Line total",
        diffTitle: "Revision diff vs baseline",
        diffHeaderTitle: "Commercial header changes",
        diffNoHeaderChanges: "No commercial header field changes.",
        diffGrandTotalDelta: "Grand total delta",
        diffBaseQtyDelta: "Base units delta",
        approvalBannerDraft: "Draft revision: mutable and without committed SO number; edit or submit for second-approver approval.",
        approvalBannerPending: "Pending independent approval: the order is locked and cannot be edited.",
        sodHint: "Independent approval rule: the revision creator or submitter cannot approve or reject their own submission.",
        noApprovePermHint: "Requires independent sales-approval authority to decide this revision.",
        decisionReasonLabel: "Approval / rejection decision reason",
        decisionReasonPlaceholder: "Record commercial verification notes or requested corrections",
        approveCta: "Approve & commit SO",
        rejectCta: "Reject revision",
        deciding: "Recording Decision...",
        submitCta: "Submit for Second-approver approval",
        submitting: "Submitting...",
        editDraftCta: "Edit this draft revision",
        amendTitle: "Create new amendment revision (rev +1)",
        amendReasonLabel: "Commercial amendment reason",
        amendReasonPlaceholder: "e.g., Delivery address change or quantity increase",
        amendCta: "Create amendment draft",
        amending: "Creating Amendment...",
        closeOrCancelTitle: "Short-Close or cancel order",
        closeOrCancelReasonLabel: "Official close / cancellation reason",
        closeOrCancelReasonPlaceholder: "Record reason for short-closing or cancelling order",
        closeCta: "Short-close order",
        cancelCta: "Cancel order",
        processingAction: "Processing...",
        revisionHistoryTitle: "Inspect frozen / active revision",
        selectRevLabel: "Displayed revision",
        approvedByPrefix: "Decided:",
        diffFieldNames: {
          customer: "Customer",
          orderDate: "Order date",
          requestedDeliveryDate: "Requested delivery",
          deliveryAddress: "Delivery address",
          paymentTermsDays: "Terms (days)",
          customerReference: "Customer ref",
        },
        diffChangeLabels: {
          ADDED: "Added",
          REMOVED: "Removed",
          MODIFIED: "Modified",
          UNCHANGED: "Unchanged",
        },
      },
      statusLabels: {
        DRAFT: "Draft",
        PENDING_APPROVAL: "Pending approval",
        APPROVED: "Approved (committed)",
        CLOSED: "Closed",
        CANCELLED: "Cancelled",
      },
      revisionStatusLabels: {
        DRAFT: "Draft",
        PENDING_APPROVAL: "Pending approval",
        APPROVED: "Approved",
        REJECTED: "Rejected",
        SUPERSEDED: "Superseded",
        CANCELLED: "Cancelled",
      },
      fulfillmentLabels: {
        NOT_APPLICABLE: "Not active",
        NOT_FULFILLED: "Unfulfilled",
        PARTIALLY_RESERVED: "Partially reserved",
        FULLY_RESERVED: "Fully reserved",
        PARTIALLY_DISPATCHED: "Partially dispatched",
        FULLY_DISPATCHED: "Fully dispatched",
        SHORT_CLOSED: "Short-closed",
      },
      errors: {
        four_eyes_self_approval_forbidden:
          "Independent approval control: the revision submitter cannot approve or reject their own sales order.",
        od09_sales_discount_policy_unresolved:
          "Sales discounts (> 0) remain disabled until the pricing policy is approved.",
        od09_credit_limit_policy_unresolved:
          "Automated credit-limit overrides remain disabled until the credit policy is approved.",
        so_has_downstream_fulfillment:
          "Cannot cancel or reduce quantities below already reserved, dispatched, or billed stock quantities.",
        customer_not_eligible:
          "Selected customer is inactive or not sales-eligible on this legal entity.",
        item_not_sales_eligible:
          "Selected item is inactive or restricted from sales on this legal entity.",
        tax_code_direction_not_output:
          "Sales orders require an Output VAT (OUTPUT) tax code.",
        tax_code_not_effective_on_date:
          "Selected output tax code is not active/effective on the sales order date.",
        invalid_quantity_or_price:
          "Line quantities and unit prices must be strictly positive (> 0).",
        so_revision_frozen_immutable:
          "This version is frozen and can no longer be changed.",
        duplicate_so_number:
          "This sales order number is already assigned in this legal entity.",
        insufficient_entity_permission:
          "Your active role grants do not permit performing this sales order action.",
      },
    },
    fulfillment: {
      heading: "Sales fulfillment, stock reservation, pick & dispatch",
      lead:
        "Allocate available stock against approved sales orders, confirm warehouse picks, and dispatch shipments with weighted-average cost-of-goods journals.",
      backToEntityLink: "Back to overview",
      refreshButton: "Refresh",
      refreshing: "Refreshing...",
      loading: "Loading sales fulfillment queue, location reservations, and shipments...",
      accessDeniedHeading: "Fulfillment & dispatch access denied",
      accessDeniedBody:
        "Your account does not hold active inventory or sales permissions for this legal entity.",
      readOnlyBanner:
        "Read-only mode: you can inspect fulfillment progress and shipments in this entity, but reserving, picking, and dispatching require inventory-management rights.",
      od10PolicyBanner:
        "Only unrestricted stock in storage and dispatch zones can be reserved or shipped; dispatch deducts inventory and posts Dr 5100 COGS / Cr 1300 Inventory Asset in one transaction.",
      policyToggleShow: "View stock reservation rules",
      policyToggleHide: "Hide rules",
      policyCards: {
        rule1Title: "1. No restricted or negative stock",
        rule1Body:
          "Quarantined (QUALITY_INSPECTION), blocked (BLOCKED), or expired lot balances have zero fulfillment availability and are rejected deterministically.",
        rule2Title: "2. Stock reservations",
        rule2Body:
          "Total reservations cannot exceed the location available balance or the unfulfilled order quantity; stock already reserved for another order cannot be allocated again.",
        rule3Title: "3. Partial dispatch & Moving-Average COGS",
        rule3Body:
          "Dispatch consumes the reservation, reduces on-hand and reserved balances in lockstep, records MOV movement, and posts balanced GL Dr 5100 COGS / Cr 1300 Inventory Asset.",
        rule4Title: "4. Commitment guard & delivery evidence",
        rule4Body:
          "Sales orders with active reservations or partial dispatches cannot be cancelled; delivery confirmation records recipient and signed POD reference.",
      },
      statsAriaLabel: "Sales fulfillment summary metrics",
      stats: {
        openOrderRemainingBaseQty: "Remaining undispatched SO units",
        activeReservedBaseQty: "Active reserved units (RSV)",
        pickedReadyToDispatchBaseQty: "Picked ready to dispatch",
        totalDispatchedCogsAmount: "Total dispatched COGS (5100)",
      },
      tabListLabel: "Fulfillment and dispatch workbench tabs",
      tabs: {
        orders: "SO fulfillment queue",
        reservationsAndPicks: "Reservations & warehouse picks",
        shipments: "Shipments, COGS & POD",
      },
      ordersPanel: {
        title: "Approved sales orders & unrestricted location allocation",
        empty: "No approved sales orders exist on this legal company yet.",
        colSoCustomer: "SO number & customer",
        colLineItem: "Line item & lot policy",
        colProgressQty: "Ordered · reserved · dispatched",
        colAvailBins: "Eligible unrestricted locations & lots",
        colAction: "Action",
        orderedPrefix: "Ordered:",
        reservedPrefix: "Reserved:",
        dispatchedPrefix: "Dispatched:",
        remainingReservePrefix: "Unallocated:",
        avgCostPrefix: "Avg Cost:",
        availPrefix: "Avail:",
        lotPrefix: "Lot:",
        lotPolicyLabels: {
          NONE: "No lot tracking",
          OPTIONAL: "Optional lot",
          REQUIRED: "Lot required",
        },
        noEligibleBins: "No UNRESTRICTED balance available",
        reserveBtn: "Reserve stock",
        drawerTitlePrefix: "Allocate stock reservation for",
        selectLocationLotLabel: "Select unrestricted location & lot balance",
        reserveQtyLabel: "Base quantity to reserve",
        notesLabel: "Warehouse reservation notes",
        notesPlaceholder: "First shipment allocation",
        submitReserveCta: "Confirm stock reservation (RSV)",
        reserving: "Reserving...",
        cancelDrawerBtn: "Cancel",
      },
      picksPanel: {
        reservationsTitle: "Active sales order reservations (inventory.stock_reservations)",
        emptyReservations: "No sales order stock reservations exist on this company yet.",
        colRsvDoc: "RSV number & status",
        colSoLineItem: "SO & item",
        colLocLot: "Warehouse · location · lot",
        colReservedBalances: "Reserved · consumed · remaining",
        colAction: "Action",
        remainingPrefix: "Rem RSV:",
        inPickPrefix: "In Pick:",
        unallocPrefix: "Pickable:",
        releaseBtn: "Release RSV",
        releasing: "Releasing...",
        createPickQuickBtn: "Create & confirm pick",
        creatingPick: "Creating Pick...",
        picksTitle: "Warehouse pick orders (fulfillment.pick_orders)",
        emptyPicks: "No warehouse pick orders exist on this company yet.",
        colPickDoc: "Pick number & date",
        colSoWarehouse: "SO & warehouse",
        colPickLines: "Location & item breakdown",
        colPickQty: "Requested · picked · dispatched",
        reqPrefix: "Req:",
        pickedPrefix: "Picked:",
        dispatchedPrefix: "Dispatched:",
        remPrefix: "Rem:",
        maxPrefix: "Max:",
        confirmPickBtn: "Confirm pick",
        confirmingPick: "Confirming...",
        openDispatchDrawerBtn: "Dispatch shipment",
        dispatchDrawerTitlePrefix: "Dispatch shipment & post COGS from",
        dispatchDateLabel: "Dispatch date",
        deliveryNoteLabel: "Delivery note reference (surat jalan)",
        deliveryNotePlaceholder: "e.g., SJ-JKT-2026-001",
        carrierNameLabel: "Carrier / fleet name",
        carrierNamePlaceholder: "e.g., internal fleet / JNE trucking",
        vehicleLabel: "Vehicle / tracking number",
        vehiclePlaceholder: "e.g., B 9412 TCD",
        dispatchQtyLabel: "Base quantity to dispatch now",
        projectedCogsPrefix: "Projected COGS posting:",
        submitDispatchCta: "Confirm dispatch & post COGS",
        dispatching: "Dispatching & Posting...",
      },
      shipmentsPanel: {
        title: "Outbound Sales Shipments, Stock Movements & COGS Ledger (fulfillment.shipments)",
        empty: "No sales shipments have been dispatched on this company yet.",
        colShipmentDoc: "Shipment number & date",
        colCustomerDelivery: "Customer, destination & delivery note",
        colItemsQty: "Items, location & dispatched qty",
        colCogsLedger: "COGS value & ledger links",
        colStatusEvidence: "Status & delivery evidence (POD)",
        colAction: "Action",
        sjPrefix: "Delivery Note:",
        movementPrefix: "Movement:",
        journalPrefix: "ledger Journal:",
        podPrefix: "POD:",
        openDeliverDrawerBtn: "Confirm POD",
        deliverDrawerTitlePrefix: "Confirm customer delivery evidence —",
        confirmedByLabel: "Recipient name at customer site",
        confirmedByPlaceholder: "e.g., tari wibowo (receiving dock)",
        evidenceRefLabel: "Signed POD / delivery receipt reference",
        evidenceRefPlaceholder: "e.g., POD-GRN-2026-001",
        submitDeliverCta: "Record delivery confirmation (DELIVERED)",
        confirmingDelivery: "Recording...",
      },
      statusLabels: {
        ACTIVE: "Active reservation",
        PARTIALLY_CONSUMED: "Partially consumed",
        FULFILLED: "Fulfilled",
        RELEASED: "Released",
        OPEN: "Open (awaiting pick)",
        PICKED: "Picked (ready to ship)",
        DISPATCHED: "Dispatched (in transit)",
        DELIVERED: "Delivered (POD confirmed)",
        CANCELLED: "Cancelled",
      },
      errors: {
        od10_insufficient_available_stock:
          "Insufficient unrestricted available stock at the selected location or lot.",
        od10_restricted_stock_not_reservable:
          "Quality inspection and blocked stock cannot be reserved or dispatched for sales.",
        lot_required_by_item_policy:
          "This item requires an explicit active stock lot selection for reservation and fulfillment.",
        lot_expired_for_fulfillment:
          "Selected stock lot is expired and cannot be used for sales fulfillment.",
        so_not_approved_for_fulfillment:
          "Only APPROVED sales orders with an official SO commitment number can be fulfilled.",
        fulfillment_exceeds_ordered_quantity:
          "Total reserved and dispatched quantities cannot exceed the approved ordered quantity.",
        reservation_locked_by_active_pick:
          "Reservation is currently allocated to an active pick order and cannot be released.",
        pick_not_ready_for_dispatch:
          "Pick order must be confirmed (PICKED) before dispatching a shipment.",
        dispatch_exceeds_picked_quantity:
          "Dispatched quantity cannot exceed the remaining picked quantity on the pick order.",
        shipment_already_delivered:
          "Delivery evidence (POD) has already been confirmed for this shipment.",
        insufficient_entity_permission:
          "Your active role grants do not permit performing this warehouse fulfillment operation.",
      },
    },
    billing: {
      heading: "Customer billing, output tax & accounts receivable",
      lead:
        "Invoice eligible dispatched shipments, determine the company's output tax, post balanced receivable and revenue journals, and issue linked credit notes.",
      backToEntityLink: "Back to overview",
      refreshButton: "Refresh",
      refreshing: "Refreshing...",
      loading: "Loading billable shipment capacity, customer invoices, and AR subledger...",
      accessDeniedHeading: "Billing & receivables access denied",
      accessDeniedBody:
        "Your account does not hold active finance or sales permissions on this legal entity.",
      readOnlyBanner:
        "Read-only mode: you can inspect customer invoices and AR balances on this entity, but drafting or posting requires active sales/finance permissions.",
      od07PolicyBanner:
        "Billing is strictly backed by dispatched shipments; output tax follows the company's effective-dated rules with mandatory Faktur Pajak or SKB evidence; posted invoices cannot be edited — correct only with a linked credit note.",
      policyToggleShow: "View billing rules",
      policyToggleHide: "Hide rules",
      policyCards: {
        rule1Title: "1. Shipment-Backed Anti-Double-Billing",
        rule1Body:
          "Invoices may only bill remaining unbilled shipment quantities; each shipped quantity can be billed only once.",
        rule2Title: "2. Mandatory output tax evidence",
        rule2Body:
          "Tax rates derive from entity OUTPUT tax rules (PPN-OUT-11 / PPN-OUT-EXEMPT); Faktur Pajak or SKB reference is required before posting with zero automated filing.",
        rule3Title: "3. AR + ledger Posting",
        rule3Body:
          "Finalizing an invoice posts Dr 1200 AR / Cr 4100 Revenue (+ Cr 2210 Output VAT) and creates the source-linked AR receivable.",
        rule4Title: "4. Permanent invoices & compensating credit notes",
        rule4Body:
          "Posted invoices are permanent and cannot be changed or deleted; corrections must be issued as linked Credit Notes with Nota Retur evidence.",
      },
      statsAriaLabel: "Customer billing and receivables summary metrics",
      stats: {
        unbilledDispatchedQty: "Unbilled dispatched units",
        openDraftInvoicesCount: "Draft / submitted invoices",
        postedRevenueNetTotal: "Net posted revenue",
        openReceivablesTotal: "Open receivables",
      },
      tabListLabel: "Customer billing and AR workbench tabs",
      tabs: {
        billable: "Billable shipments",
        invoices: "Invoices & credit notes",
        receivables: "AR subledger",
      },
      billablePanel: {
        title: "Dispatched shipment lines with remaining billable capacity",
        empty: "All shipments on this company are fully billed or no outbound shipments exist yet.",
        colShipmentSo: "Shipment & sales order",
        colCustomerItem: "Customer & item",
        colCapacity: "Shipped · billed · eligible",
        colUnitPrice: "Base unit price",
        colAction: "Action",
        shippedPrefix: "Shipped:",
        billedPrefix: "Billed:",
        eligiblePrefix: "Eligible:",
        draftInvoiceBtn: "Draft invoice",
        drawerTitlePrefix: "Compose customer invoice draft from",
        cancelBtn: "Cancel",
        invoiceDateLabel: "Invoice date",
        dueDateLabel: "Due date",
        taxCodeLabel: "Output tax code (OUTPUT)",
        evidenceRefLabel: "Faktur pajak / SKB evidence ref (optional on draft)",
        evidenceRefPlaceholder: "e.g., FP-010.001-26.00000001",
        billQtyLabel: "Quantity to bill",
        maxPrefix: "Max:",
        notesLabel: "Invoice notes",
        notesPlaceholder: "Partial billing for first delivery",
        previewSubtotal: "Taxable subtotal (DPP)",
        previewTax: "Output tax",
        previewGrandTotal: "Invoice total",
        submitDraftCta: "Save invoice draft",
        creatingDraft: "Saving Draft...",
      },
      invoicesPanel: {
        title: "Customer invoices & credit notes ledger (billing.customer_invoices)",
        empty: "No customer invoices or credit notes exist on this company yet.",
        colDocType: "Document & date",
        colCustomerSo: "Customer & SO",
        colTaxEvidence: "Tax classification & evidence",
        colAmounts: "DPP · tax · grand total",
        colStatusLedger: "Status & ledger link",
        colAction: "Action",
        subtotalPrefix: "DPP:",
        taxPrefix: "Tax:",
        evidencePrefix: "Ref:",
        journalPrefix: "ledger:",
        creditOfPrefix: "Credits:",
        submitBtn: "Submit to finance",
        submitting: "Submitting...",
        cancelBtn: "Cancel",
        cancelling: "Cancelling...",
        postBtn: "Post AR & ledger",
        creditBtn: "Credit note",
        postDrawerTitlePrefix: "Confirm irreversible posting for",
        postWarningBanner:
          "This action is irreversible: the invoice will be permanently locked, a balanced GL journal (Dr 1200 / Cr 4100 + Cr 2210) will be posted, and an AR receivable will be created.",
        postEvidenceLabel: "Faktur pajak / SKB evidence reference (required)",
        postEvidencePlaceholder: "e.g., FP-010.001-26.00000001 or SKB-2026-01",
        postPreviewHeader: "ledger posting preview",
        glPreviewDrAr: "Accounts receivable",
        glPreviewCrRevenue: "Cr 4100 sales revenue",
        glPreviewCrOutputVat: "Cr 2210 output VAT payable",
        confirmPostCta: "Finalize & post permanently",
        posting: "Posting AR & ledger...",
        creditDrawerTitlePrefix: "Issue compensating credit note for",
        creditDateLabel: "Credit note date",
        creditEvidenceLabel: "Nota retur / tax evidence reference (required)",
        creditEvidencePlaceholder: "e.g., NR-2026-0001",
        creditQtyLabel: "Quantity to credit",
        creditMaxPrefix: "Rem:",
        creditNotesLabel: "Correction / return reason",
        creditNotesPlaceholder: "Quantity or quality adjustment",
        confirmCreditCta: "Finalize & post credit note",
        postingCredit: "Posting Credit Note...",
      },
      receivablesPanel: {
        title: "Customer accounts receivable subledger (ar.customer_receivables)",
        empty: "No posted customer receivables exist on this company yet.",
        colArDoc: "AR number & invoice",
        colCustomer: "Customer",
        colDates: "Invoice & due date",
        colOriginalCredited: "Original · credited · received",
        colOpenBalance: "Open AR balance",
        colStatusGl: "Status & ledger journal",
        originalPrefix: "Orig:",
        creditedPrefix: "Credited:",
        receivedPrefix: "Paid:",
        duePrefix: "Due:",
      },
      docTypeLabels: {
        INVOICE: "Customer invoice",
        CREDIT_NOTE: "Credit note",
      },
      statusLabels: {
        DRAFT: "Draft",
        SUBMITTED: "Submitted",
        POSTED: "Posted",
        CANCELLED: "Cancelled",
      },
      arStatusLabels: {
        OPEN: "Open",
        PARTIALLY_SETTLED: "Partially Settled/Credited",
        SETTLED: "Settled",
        CREDITED: "Fully credited",
      },
      errors: {
        billing_exceeds_shipped_capacity:
          "Requested billing quantity exceeds the remaining unbilled shipment quantity.",
        billing_tax_evidence_required:
          "A Faktur Pajak or tax facility SKB evidence reference is required before posting.",
        billing_credit_tax_evidence_required:
          "A Nota Retur reference is required when issuing a credit note against a taxable invoice.",
        billing_credit_exceeds_invoiced_qty:
          "Credit note quantity exceeds remaining creditable invoice quantity.",
        ar_credit_exceeds_open_amount:
          "Credit note total exceeds the remaining open Accounts Receivable balance.",
        gl_period_closed:
          "The accounting period for this document date is closed.",
        gl_period_not_found:
          "No open accounting period exists for this document date.",
        insufficient_entity_permission:
          "Your active role grants do not permit performing this billing or posting operation.",
      },
    },
    receivables: {
      heading: "Customer receipts, allocation & AR aging",
      lead:
        "Import inbound bank statement CREDIT lines, confirm customer receipts (Dr 1110 Bank / Cr 1200 AR Control), allocate across one or multiple open invoices while tracking unapplied balances, and review GL-reconciled AR Aging.",
      backToEntityLink: "Back to overview",
      refreshButton: "Refresh",
      refreshing: "Refreshing...",
      loading: "Loading inbound bank statement lines, customer receipts, and AR aging...",
      accessDeniedHeading: "Receivables & aging access denied",
      accessDeniedBody:
        "Your account does not hold active finance or sales permissions on this legal entity.",
      readOnlyBanner:
        "Read-only mode: you can inspect customer receipts and receivables aging in this entity, but importing statements, confirming receipts, allocating, and reversing require journal-posting rights.",
      od09PolicyBanner:
        "Receipts require deduplicated inbound bank CREDIT lines; the sum of allocations cannot exceed receipt or open invoice balances; unapplied remainders stay explicitly tracked.",
      policyToggleShow: "View receipt allocation rules",
      policyToggleHide: "Hide rules",
      policyCards: {
        rule1Title: "1. Anti-Duplicate inbound bank lines",
        rule1Body:
          "Every inbound CREDIT statement line is guarded by a digital fingerprint so one bank credit is never recognized twice.",
        rule2Title: "2. Amount conservation & unapplied funds",
        rule2Body:
          "Allocations cannot exceed receipt amount or invoice open balance; any unallocated remainder is explicitly carried as Unapplied balance.",
        rule3Title: "3. ledger 1200 control reconciliation",
        rule3Body:
          "GL 1200 AR Control always reconciles to Total Open Receivables minus Total Unapplied Customer Receipts.",
        rule4Title: "4. Compensating reversal",
        rule4Body:
          "Reversing a receipt posts Dr 1200 / Cr 1110, restores allocated invoice open amounts, and unmatches the source bank statement line.",
      },
      statsAriaLabel: "Receivables and ledger 1200 reconciliation summary metrics",
      stats: {
        totalOpenReceivables: "Total open receivables",
        totalUnappliedReceipts: "Unapplied receipts",
        netArSubledger: "Net AR subledger",
        glArControlBalance: "Ledger 1200 control balance",
        glReconciledBadge: "Ledger 1200 matches the subledger",
        glVarianceBadge: "Ledger control variance",
      },
      tabListLabel: "Customer receipts and AR aging workbench tabs",
      tabs: {
        bankAndReceipts: "Inbound bank (CREDIT)",
        allocations: "Receipts & allocations",
        aging: "AR aging",
      },
      bankPanel: {
        title: "Inbound bank statement lines (bank credits)",
        empty: "No inbound CREDIT bank statement lines have been imported on this company yet.",
        importCsvBtn: "Import bank CSV",
        colDateRef: "Value date & bank ref",
        colBankCounterparty: "Bank account & counterparty",
        colAmount: "Inbound amount",
        colStatus: "Reconciliation status",
        colAction: "Action",
        confirmReceiptBtn: "Confirm receipt",
        importDrawerTitle: "Import inbound bank statement (CSV · deduplicated)",
        bankAccountLabel: "Company bank account",
        stmtRefLabel: "Statement reference",
        stmtDateLabel: "Statement date",
        csvLabel: "CSV Rows (ValueDate,Direction,Amount,BankReference,Counterparty,Description)",
        submitImportCta: "Import statement lines",
        importing: "Importing...",
        cancelBtn: "Cancel",
        confirmDrawerTitlePrefix: "Confirm customer receipt & initial allocation —",
        customerLabel: "Identify customer",
        receiptDateLabel: "Receipt posting date",
        notesLabel: "Receipt notes",
        notesPlaceholder: "Customer transfer settlement",
        initialAllocHeader: "Initial Allocation to Open Invoices (Optional — remainder stays Unapplied)",
        receivedPrefix: "Received:",
        allocatedPrefix: "Allocated:",
        unappliedPrefix: "Unapplied:",
        openInvoicePrefix: "Open:",
        noOpenInvoicesForCustomer: "This customer currently has no open invoices — 100% of the receipt will be recorded as Unapplied balance.",
        confirmReceiptCta: "Confirm & post journal",
        confirming: "Posting...",
      },
      receiptsPanel: {
        title: "Customer receipts & invoice allocations ledger",
        empty: "No confirmed customer receipts exist on this company yet.",
        colReceiptDoc: "RCT number & date",
        colCustomerBank: "Customer & bank ref",
        colAmounts: "Received · allocated · unapplied",
        colAllocations: "Invoice allocations",
        colStatusGl: "Status & ledger journal",
        colAction: "Action",
        receivedPrefix: "Rcvd:",
        allocatedPrefix: "Alloc:",
        unappliedPrefix: "Unapp:",
        bankRefPrefix: "Bank:",
        journalPrefix: "ledger:",
        reversalJournalPrefix: "Rev:",
        allocateBtn: "Allocate",
        reverseBtn: "Reverse",
        allocateDrawerTitlePrefix: "Allocate remaining unapplied funds for",
        noOpenInvoicesToAllocate: "No open invoices are currently available for this customer.",
        confirmAllocateCta: "Save allocations",
        allocating: "Allocating...",
        reverseDrawerTitlePrefix: "Reverse confirmed customer receipt",
        reverseDateLabel: "Reversal posting date",
        reverseReasonLabel: "Reversal reason (required)",
        reverseReasonPlaceholder: "e.g., Bank recall / misidentified customer",
        confirmReverseCta: "Confirm reversal",
        reversing: "Reversing...",
      },
      agingPanel: {
        title: "Customer accounts receivable aging schedule",
        empty: "No open receivables or unapplied customer receipts as of this date.",
        asOfLabel: "As Of Date:",
        colCustomer: "Customer",
        colCurrent: "Current",
        col1To30: "1–30 Days",
        col31To60: "31–60 Days",
        col61To90: "61–90 Days",
        colOver90: "> 90 Days",
        colUnapplied: "Unapplied",
        colNetAr: "Net AR",
        totalRowLabel: "Company total",
      },
      bankStatusLabels: {
        UNMATCHED: "Unmatched",
        PARTIALLY_MATCHED: "Partially matched",
        MATCHED: "Reconciled",
      },
      receiptStatusLabels: {
        CONFIRMED: "Received (unapplied)",
        PARTIALLY_ALLOCATED: "Partially allocated",
        ALLOCATED: "Fully allocated",
        REVERSED: "Reversed",
      },
      errors: {
        duplicate_bank_statement_line:
          "Duplicate bank statement line detected (the same fingerprint was already imported).",
        ar_bank_line_already_recognized:
          "This bank statement line has already been recognized as a customer receipt.",
        ar_allocation_exceeds_unapplied:
          "Total allocation exceeds the remaining unapplied receipt balance.",
        ar_allocation_exceeds_open_amount:
          "Allocation amount exceeds the remaining open balance on the target invoice.",
        gl_period_closed:
          "The accounting period for this transaction date is closed.",
        insufficient_entity_permission:
          "Your active role grants do not permit performing this receipt or allocation operation.",
      },
    },
    reports: {
      heading: "Reports & close",
      lead: "Check the trial balance, profit & loss and balance sheet, compare control accounts with the underlying records, and close the period.",
      backToEntity: "Back to company overview",
      readOnlyNotice:
        "Read-only mode in active entity: you can inspect statements, drill into GL journals, and export CSV, while period close/lock/reopen actions require finance permissions.",
      governanceTitle: "Opening balances & period reopen policy (pending approval)",
      governanceBody:
        "Closing a period blocks new postings and records a close review that cannot be changed. Reopening is only possible from a closed period and always needs a written reason; locked periods stay closed for good.",
      close: {
        checklistTitle: "Close checklist (in order)",
        checklistLoading: "Loading checklist...",
        required: "Required",
        optional: "Optional",
        status_DONE: "Done",
        status_PENDING: "Needs action",
        status_BLOCKED: "Not met",
        status_NOT_APPLICABLE: "None",
        status_OPTIONAL: "Not set",
        item_PRIOR_PERIODS_CLOSED: "Earlier periods closed",
        item_AR_LOCKED: "Lock A/R",
        item_AP_LOCKED: "Lock A/P",
        item_DISPATCHED_UNINVOICED_REVIEWED: "Dispatched-but-uninvoiced reviewed",
        item_RECOGNITION_POSTED: "Revenue and expense recognition posted",
        item_STANDARD_COST_VARIANCE_REVIEWED: "Standard cost variances reviewed",
        item_FIXED_ASSET_DEPRECIATION: "Fixed asset depreciation posted",
        item_FX_REVALUATION: "Period-end FX revaluation",
        item_BALANCE_PROJECTION: "Period balances match journal lines",
        item_TRIAL_BALANCE: "Trial balance balanced",
        item_CONTROL_RECONCILIATIONS: "Control accounts match subledgers",
        openPeriodsPrefix: "Still open:",
        changedSinceAck: "The list changed since it was reviewed; review again.",
        variancesPrefix: "Variances:",
        completedBy: "by",
        dispatchedTitle: "Dispatched by period end but not invoiced",
        colShipment: "Shipment",
        colDate: "Dispatch date",
        colCustomer: "Customer",
        colItem: "Item",
        colOpenQty: "Uninvoiced qty",
        colCogs: "Related COGS",
        ackNoteLabel: "Review note (required)",
        ackButton: "Mark as reviewed",
        ackBusy: "Saving...",
        ackNoteRequired: "Write a review note.",
        cannotClose: "Complete the required items above before closing the period.",
        requestsTitle: "Reopen requests",
        requestsEmpty: "No reopen requests yet.",
        kind_PERIOD_REOPEN: "Period",
        kind_FISCAL_YEAR_REOPEN: "Fiscal year",
        reqStatus_PENDING: "Waiting for approval",
        reqStatus_APPROVED: "Approved",
        reqStatus_REJECTED: "Rejected",
        reqStatus_CANCELLED: "Cancelled",
        requestedBy: "Requested by",
        decidedBy: "Decided by",
        affected: "Periods that will reopen:",
        decisionNoteLabel: "Decision note (required)",
        approve: "Approve & reopen",
        reject: "Reject",
        cancel: "Cancel request",
        decisionNoteRequired: "Write a decision note.",
        selfNotice: "You requested this; another person with period-approval permission must decide it.",
      },
      range: {
        fromLabel: "From period",
        toLabel: "To period",
        ytdButton: "Year to date",
        singleButton: "Single period",
        rangeCaption: "Report range",
        priorUnclosed: "Prior years' earnings not yet closed",
        cashFlowTitle: "Cash flow (indirect method)",
        cashFlowNetIncome: "Net income / (loss)",
        cashFlowOperating: "Working capital and operating account changes",
        cashFlowOperatingTotal: "Net cash from operating activities",
        cashFlowInvesting: "Net cash from investing activities",
        cashFlowInvestingNote: "No investing accounts yet (fixed assets come later).",
        cashFlowFinancing: "Net cash from financing activities",
        cashFlowNetChange: "Net increase / (decrease) in cash",
        cashFlowOpening: "Opening cash",
        cashFlowClosing: "Closing cash",
        cashFlowReconciled: "Cash flow agrees with the change in cash balances",
        cashFlowNotReconciled: "Cash flow does NOT agree with the change in cash balances",
        cashFlowNoLines: "No changes in this range.",
      },
      periodLabel: "Reporting period",
      refreshButton: "Refresh",
      exportCsvButton: "Export trial balance CSV",
      kpiTbBalanceLabel: "Trial balance total",
      kpiTbBalancedBadge: "Balanced",
      kpiTbUnbalancedBadge: "Unbalanced",
      kpiNetIncomeLabel: "Net income / (loss)",
      kpiTotalAssetsLabel: "Total assets",
      kpiControlStatusLabel: "Control accounts",
      kpiAllReconciled: "5/5 reconciled",
      kpiVariancesFound: "Variance found",
      tabReconciliationClose: "Reconciliation & close",
      tabTrialBalance: "Trial balance",
      tabStatements: "P&L & balance sheet",
      tabAgingSummary: "Supplier & customer aging",
      reconciliationsTitle: "5 control account reconciliations",
      reconciliationsSubtitle:
        "Compares posted general ledger control balances against operational records (cash and bank, receivables, inventory, received-not-yet-billed goods, and payables).",
      colControlAccount: "Control account",
      colGlBalance: "ledger balance",
      colSubledgerBalance: "Subledger balance",
      colVariance: "Variance",
      colOpenItems: "Open items",
      colStatus: "Status",
      colDrilldown: "Drilldown",
      drilldownButton: "Inspect ledger",
      periodCloseTitle: "Financial periods & close controls",
      periodCloseSubtitle:
        "Close a period to block further postings, permanently lock after review, or reopen a CLOSED period with written justification.",
      colPeriodCode: "Period",
      colDateRange: "Date range",
      colPeriodStatus: "Status",
      colCloseNote: "Latest note",
      colActions: "Actions",
      closePeriodButton: "Close period",
      lockPeriodButton: "Lock permanently",
      reopenPeriodButton: "Reopen",
      closeHistoryTitle: "Period close audit history",
      closeHistoryEmpty: "No period close or reopen reviews recorded yet in this company.",
      colReviewTime: "Timestamp (WIB)",
      colReviewAction: "Action",
      colReviewTb: "Trial balance total",
      colReviewVariances: "Control variances",
      colReviewReason: "Note / reason",
      tbTitle: "Trial balance",
      tbSubtitle: "Select an account to see its journal entries.",
      colAccount: "Account",
      colType: "Type",
      colOpeningDr: "Opening debit",
      colOpeningCr: "Opening credit",
      colPeriodDr: "Period debit",
      colPeriodCr: "Period credit",
      colEndingDr: "Closing debit",
      colEndingCr: "Closing credit",
      tbTotalLabel: "Trial balance total",
      tbEmpty: "No active ledger accounts found in this company.",
      pnlTitle: "Profit & loss statement",
      pnlRevenueHeading: "Revenue",
      pnlExpenseHeading: "Cost of goods sold & expenses",
      pnlTotalRevenue: "Total revenue",
      pnlTotalExpense: "Total expense",
      pnlNetIncome: "Net income / (loss)",
      bsTitle: "Balance sheet",
      bsAssetHeading: "Assets",
      bsLiabilityHeading: "Liabilities",
      bsEquityHeading: "Equity",
      bsCurrentEarnings: "Current year earnings",
      bsTotalAssets: "Total assets",
      bsTotalLiabEquity: "Total liabilities & equity",
      bsBalancedBadge: "Balanced",
      bsUnbalancedBadge: "Out of balance",
      agingTitle: "AP & AR aging summary",
      agingSubtitle: "Open balance distribution by due-date group as of the selected period end date.",
      agingApHeading: "Accounts payable aging",
      agingArHeading: "Accounts receivable aging",
      agingCurrent: "Current",
      aging1To30: "1–30 Days",
      aging31To60: "31–60 Days",
      aging61To90: "61–90 Days",
      agingOver90: "> 90 Days",
      agingTotalOpen: "Total open",
      agingOpenCountSuffix: "open items",
      drilldownTitle: "ledger account ledger drilldown",
      drilldownLoading: "Loading posted journal lines...",
      drilldownEmpty: "No posted journal entries found for this account in the selected range.",
      drilldownCloseButton: "Close panel",
      colJournalNumber: "Journal #",
      colPostingDate: "Date",
      colSource: "Module / source",
      colDescription: "Description",
      colDebit: "Debit",
      colCredit: "Credit",
      colRunningBalance: "Running balance",
      drawerCloseTitle: "Close financial period",
      drawerLockTitle: "Permanently lock financial period",
      drawerReopenTitle: "Reopen closed period",
      drawerNoteLabel: "Close note (optional)",
      drawerNotePlaceholder: "e.g. All 5 control accounts reconciled; ready for month-end close.",
      drawerReasonLabel: "Reopen justification (required)",
      drawerReasonPlaceholder: "e.g. Late month-end adjustment approved by Group Controller.",
      drawerSubmitClose: "Confirm close period",
      drawerSubmitLock: "Confirm permanent lock",
      drawerSubmitReopen: "Request reopen",
      drawerCancel: "Cancel",
      drawerBusy: "Processing...",
      successClosed: "Financial period closed and close review recorded.",
      successLocked: "Financial period permanently locked (LOCKED).",
      successReopened: "Reopen request saved; it waits for approval by another person.",
      statusLabels: {
        OPEN: "Open",
        CLOSED: "Closed",
        LOCKED: "Locked",
      },
      reconciliationStatusLabels: {
        RECONCILED: "Reconciled",
        VARIANCE: "Variance",
        UNMAPPED: "Unmapped",
      },
      actionTypeLabels: {
        CLOSED: "Closed",
        LOCKED: "Locked",
        REOPENED: "Reopened",
      },
      accountTypeLabels: {
        ASSET: "Asset",
        LIABILITY: "Liability",
        EQUITY: "Equity",
        REVENUE: "Revenue",
        EXPENSE: "Expense",
      },
      kpiAriaLabel: "Accounting KPI summary",
      sourceModuleLabels: {
        DEMO_SEED: "Opening seed",
        MANUAL_GL: "Manual ledger",
        GL_REVERSAL: "ledger reversal",
        GL_MANUAL: "Manual ledger journal",
        INVENTORY: "Inventory",
        PROCUREMENT: "Procurement",
        AP: "Accounts payable",
        PAYABLES: "Accounts payable",
        CASH: "Cash & bank",
        PAYMENTS: "Payments & bank",
        FULFILLMENT: "Fulfillment",
        BILLING: "Billing",
        AR: "Accounts receivable",
        RECEIVABLES: "Accounts receivable",
      },
      sourceDocumentTypeLabels: {
        OPENING_SEED: "Opening balance",
        MANUAL_JOURNAL: "Manual journal",
        JOURNAL_ENTRY: "ledger journal entry",
        JOURNAL_REVERSAL: "Reversal entry",
        PURCHASE_ORDER: "Purchase order",
        GOODS_RECEIPT: "Goods receipt (GRN)",
        VALUED_ACCEPTANCE: "Valued acceptance",
        SUPPLIER_INVOICE: "Supplier invoice",
        SUPPLIER_BILL: "Supplier bill",
        SUPPLIER_RETURN: "Supplier return",
        SUPPLIER_CREDIT_NOTE: "Supplier credit note",
        SUPPLIER_PAYMENT: "Supplier payment",
        BANK_PAYMENT_MATCH: "Bank payment match",
        BANK_PAYMENT_RECONCILIATION: "Bank reconciliation",
        BANK_PAYMENT_REJECTION: "Bank rejection",
        SALES_ORDER: "Sales order",
        SALES_SHIPMENT: "Sales dispatch",
        CUSTOMER_INVOICE: "Customer invoice",
        CUSTOMER_CREDIT_NOTE: "Customer credit note",
        CUSTOMER_RECEIPT: "Customer receipt",
        CUSTOMER_RECEIPT_REVERSAL: "Receipt reversal",
        BUSINESS_DOCUMENT: "Business document",
        FINANCIAL_PERIOD: "Financial period",
        OUTBOX_MESSAGE: "Integration outbox",
        BANK_STATEMENT: "Bank statement",
        PICK_ORDER: "Pick order",
        STOCK_RESERVATION: "Stock reservation",
        STOCK_MOVEMENT: "Stock movement",
        RECEIPT_INSPECTION: "Receipt inspection",
        ITEM: "Catalog item",
        PARTNER: "Business partner",
        WAREHOUSE: "Warehouse",
        TAX_CODE: "Tax code",
        GL_ACCOUNT: "ledger account",
        APPROVAL_CASE: "Approval case",
        INVITATION: "User invitation",
        ENTITY_ACCESS_GRANT: "Company access grant",
        REPLACEMENT_AUTHORIZATION: "Replacement authorization (RPA)",
        SUPPLIER_CREDIT: "Supplier credit (SCN)",
      },
      errors: {
        prior_period_not_closed: "Close the earlier periods first.",
        dispatched_uninvoiced_unacknowledged: "Review the dispatched-but-uninvoiced list before closing.",
        recognition_required: "Post recognition due before closing the period.",
        reopen_request_pending: "A reopen request for this period is already waiting.",
        later_period_locked: "A later period is permanently locked, so this period cannot be reopened.",
        four_eyes_violation: "You cannot decide your own request.",
        reopen_request_already_decided: "This request has already been decided. Reload.",
        reopen_request_cancel_forbidden: "Only the requester can cancel the request.",
        reopen_decision_invalid: "Write a decision note.",
        period_not_closed: "This period is still open.",
        close_task_note_required: "Write a review note.",
        period_soft_locked: "The period is locked for this area; posting needs the lock-override permission.",
        step_up_required: "Re-verify your identity, then repeat this action.",
        fiscal_year_closed: "The fiscal year is closed; reopen the fiscal year instead of its periods.",
        invalid_report_range: "The report range must stay inside one fiscal year and the from-period must not follow the to-period.",
        period_balance_projection_mismatch: "Period balances do not match journal lines; close is blocked. Contact an administrator.",
        period_close_control_variance:
          "Period close blocked because one or more GL control accounts have an unresolved variance.",
        period_not_open: "Period is not OPEN and cannot be closed.",
        period_must_be_closed_before_lock:
          "Period must be CLOSED before it can be permanently locked.",
        period_locked_reopen_blocked:
          "Locked periods are permanently frozen and cannot be reopened until the reopen policy is approved.",
        period_reopen_reason_required:
          "A written justification is mandatory to reopen a closed financial period.",
        insufficient_entity_permission:
          "Your active entity role grants do not permit performing this period action.",
      },
    },
    documents: {
      heading: "Business documents, evidence trails & operations",
      lead: "Upload and link transaction evidence with integrity verification, time-limited signed downloads, PDF summaries, exception queues, outbox diagnostics, and company audit trails.",
      backToEntity: "Back to company overview",
      readOnlyNotice:
        "Read-only mode in active entity: you can inspect documents, download with signed tokens, and export audit CSVs, while evidence uploads and outbox retries require write permissions.",
      governanceTitle: "Document retention & sharing policy (pending approval)",
      governanceBody:
        "All business documents and evidence links are permanent and never mutate posted financial facts. No public URLs exist; every download validates the active session and a short-lived signed token.",
      kpiAriaLabel: "Documents and operations KPI summary",
      kpiTotalDocs: "Linked documents & evidence",
      kpiExceptions: "Active exception queue",
      kpiAuditEvents: "Company audit trail records",
      kpiOutboxStatus: "Integration outbox (failed / pending)",
      kpiNoExceptions: "Clear",
      kpiExceptionsActive: "Needs review",
      kpiOutboxHealthy: "Healthy",
      kpiOutboxFailedSuffix: "failed",
      uploadOpenButton: "Upload & link evidence",
      exportAuditCsvButton: "Export audit CSV",
      refreshButton: "Refresh",
      searchPlaceholder: "Search document number, file, reference, or audit...",
      filterCategoryAll: "All categories",
      tabDocuments: "Documents & evidence",
      tabExceptionsOutbox: "Exceptions & outbox",
      tabAudit: "Company audit trail",
      drawerTitle: "Upload document & link to source transaction",
      drawerFileLabel: "Select file (PDF, PNG, JPEG, CSV, TXT · max 5 MB)",
      drawerCategoryLabel: "Evidence category",
      drawerSourceModuleLabel: "Source module",
      drawerSourceTypeLabel: "Source document type",
      drawerSourceNumberLabel: "Source document number",
      drawerSourceNumberPlaceholder: "e.g. PO-2026-00001 or INV-2026-00001",
      drawerSourceIdLabel: "Source reference ID",
      drawerSourceIdPlaceholder: "e.g. PO-2026-00001",
      drawerNotesLabel: "Evidence notes (optional)",
      drawerNotesPlaceholder: "e.g. Validated Faktur Pajak for Q4 customer invoice.",
      drawerSubmit: "Upload & link evidence",
      drawerBusy: "Uploading...",
      drawerCancel: "Cancel",
      docsTitle: "Linked business documents & evidence",
      docsEmpty: "No evidence documents have been linked in this company yet.",
      colDocNumber: "Document #",
      colFile: "File",
      colCategory: "Category",
      colSourceRef: "Source reference",
      colIntegrity: "Integrity (SHA-256)",
      colUploadedAt: "Uploaded (WIB)",
      colActions: "Actions",
      downloadButton: "Secure download",
      pdfSummaryButton: "PDF summary",
      exceptionsTitle: "Operational exception queue",
      exceptionsEmpty: "No open operational exceptions in this company.",
      outboxTitle: "Integration outbox diagnostics",
      outboxEmpty: "No outbox messages recorded in this company.",
      colTopic: "Topic",
      colStatus: "Status",
      colAttempts: "Attempts",
      colLastError: "Last error",
      colCreatedAt: "Created (WIB)",
      retryButton: "Retry",
      auditTitle: "Company audit trail",
      auditEmpty: "No audit events matched the current filter.",
      colEventType: "Event",
      colSubject: "Subject",
      colSummary: "Summary",
      colTime: "Timestamp (WIB)",
      successUploaded: "Evidence document uploaded, integrity verified, and linked.",
      successRetried: "Failed outbox message requeued to PENDING.",
      categoryLabels: {
        TAX_EVIDENCE: "Tax evidence",
        DELIVERY_PROOF: "Delivery proof (POD)",
        SUPPLIER_INVOICE: "Supplier invoice",
        BANK_ADVICE: "Bank advice",
        CONTRACT: "Commercial contract",
        GENERAL: "General document",
      },
      severityLabels: {
        HIGH: "High",
        MEDIUM: "Medium",
        LOW: "Low",
      },
      outboxStatusLabels: {
        PENDING: "Pending",
        PROCESSED: "Processed",
        FAILED: "Failed",
      },
      errors: {
        unsafe_file_content: "File rejected by security inspection (unsafe binary or script payload detected).",
        unsupported_media_type: "Unsupported file type. Allowed: PDF, PNG, JPEG, CSV, TXT.",
        file_too_large: "File exceeds the 5 MB size limit.",
        insufficient_entity_permission: "Your active company role grants do not permit this document action.",
      },
    },
  },
};

export function formatJakartaDateTime(isoUtc: string | null | undefined, locale: SupportedLocale): string {
  if (!isoUtc) return "—";
  const date = new Date(isoUtc);
  if (Number.isNaN(date.getTime())) return "—";
  return new Intl.DateTimeFormat(locale, {
    dateStyle: "medium",
    timeStyle: "medium",
    timeZone: "Asia/Jakarta",
  }).format(date);
}

export function formatIdr(amount: number | string): string {
  const numeric = typeof amount === "number" ? amount : Number(amount || 0);
  return new Intl.NumberFormat("id-ID", {
    style: "currency",
    currency: "IDR",
    maximumFractionDigits: 2,
  }).format(Number.isFinite(numeric) ? numeric : 0);
}

export function formatUnitCostIdr(amount: number | string): string {
  const numeric = typeof amount === "number" ? amount : Number(amount || 0);
  return new Intl.NumberFormat("id-ID", {
    style: "currency",
    currency: "IDR",
    minimumFractionDigits: 0,
    maximumFractionDigits: 6,
  }).format(Number.isFinite(numeric) ? numeric : 0);
}

export function todayJakartaDate(): string {
  return new Intl.DateTimeFormat("en-CA", {
    timeZone: "Asia/Jakarta",
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
  }).format(new Date());
}
