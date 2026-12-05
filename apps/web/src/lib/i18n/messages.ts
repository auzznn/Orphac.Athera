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
      heading: "Masuk ke Sistem Operasional",
      subtitle: "Masuk dengan akun organisasi Anda.",
      emailLabel: "Email Perusahaan",
      emailPlaceholder: "nama@perusahaan.co.id",
      passwordLabel: "Kata Sandi",
      rememberLabel: "Tetap masuk setelah peramban ditutup (maks. 12 jam; keluar setelah 30 menit tanpa aktivitas)",
      submitIdle: "Masuk ke Athera",
      submitBusy: "Memverifikasi kredensial...",
      showPassword: "Tampilkan kata sandi",
      hidePassword: "Sembunyikan kata sandi",
      mfaChallengeBody: "Masukkan kode 6 digit dari aplikasi Authenticator untuk menyelesaikan proses masuk.",
      mfaCodeLabel: "Kode Sekali Pakai",
      mfaCodePlaceholder: "123456",
      mfaMethodTotp: "Kode authenticator",
      mfaMethodRecovery: "Kode pemulihan",
      mfaRecoveryLabel: "Kode Pemulihan",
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
      scopeUnboundHint: "Hubungi Administrator Organisasi untuk keanggotaan tenant dan izin entitas.",
      scopeBoundHint: "Konteks tenant dan entitas diterapkan pada setiap permintaan sesuai hak akses Anda.",
      selectScope: "Pilih Entitas",
      switchScopeLabel: "Ganti ruang kerja entitas",
      scopeMenuHeading: "Entitas",
      openDirectoryLink: "Buka Direktori Ruang Kerja",
      activeTag: "Aktif",
      signOut: "Keluar",
      signingOut: "Mengakhiri sesi...",
      logoutError: "Gagal mengakhiri sesi dengan aman. Coba lagi.",
      navTitle: "Modul Operasional",
      openMenu: "Buka menu navigasi",
      closeMenu: "Tutup menu navigasi",
      navItems: {
        overview: "Ringkasan Sesi",
        workspaces: "Ruang Kerja Entitas",
        invitations: "Terima Undangan",
        partners: "Mitra Bisnis",
        catalog: "Katalog & Satuan",
        approvals: "Persetujuan",
        procurement: "Pengadaan",
        receiving: "Penerimaan Gudang",
        returns: "Retur & Kredit Pemasok",
        inventory: "Persediaan",
        payables: "Hutang Usaha (AP)",
        payments: "Pembayaran & Bank",
        sales: "Penjualan",
        fulfillment: "Pemenuhan & Pengiriman",
        billing: "Penagihan & Piutang (AR)",
        receivables: "Penerimaan & Umur Piutang",
        finance: "Keuangan & GL",
        reports: "Laporan & Tutup Buku",
        documents: "Dokumen & Jejak Bukti",
        admin: "Administrasi",
      },
      lockedSuffix: "Tidak diotorisasi pada entitas ini",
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
      sessionHeading: "Ringkasan Identitas & Otorisasi Sesi",
      sessionLead: "Status akun dan ruang kerja aktif Anda.",
      recordCardTitle: "Rekam Identitas Akun",
      fieldUser: "Nama Tampilan",
      fieldEmail: "Email Terdaftar",
      fieldLocale: "Preferensi Bahasa",
      fieldLastLogin: "Masuk Terakhir (WIB)",
      fieldWorkspaceStatus: "Status Ruang Kerja",
      workspaceAccessActive: "Aktif",
      fieldAuthorizedCount: "Entitas Diotorisasi",
      fieldMfaStatus: "Autentikator MFA (TOTP)",
      boundaryTitle: "Batas Akses Anda",
      boundaryBody:
        "Setiap permintaan ruang kerja diverifikasi terhadap keanggotaan dan izin entitas Anda; data di luar hak akses Anda tidak dapat dibaca maupun diubah.",
      nextStepHeading: "Ruang Kerja Entitas Hukum",
      nextStepBodyActive:
        "Buka direktori ruang kerja untuk masuk ke entitas hukum yang Anda miliki atau berpindah konteks secara aman.",
      nextStepBodyEmpty:
        "Akun ini belum memiliki keanggotaan tenant atau izin entitas aktif. Gunakan token undangan atau hubungi admin organisasi.",
      openDirectoryCta: "Buka Direktori Ruang Kerja",
      loadingSession: "Memeriksa sesi aktif...",
      errorHeading: "Gagal Memverifikasi Sesi",
      errorRetry: "Coba Lagi",
      errorBackToLogin: "Kembali ke Masuk",
      search: {
        trigger: "Cari halaman atau entitas…",
        label: "Cari atau lompat ke",
        tooltip: "Cari (\u2318K)",
        groupPages: "Halaman",
        groupEntities: "Entitas",
        empty: "Tidak ada hasil.",
        hints: "↑↓ pilih · ↵ buka · esc tutup",
      },
      entityMenuHeading: "Entitas",
      settings: "Pengaturan",
    },
    stepUp: {
      title: "Verifikasi Ulang Diperlukan",
      description: "Aksi yang Anda coba memerlukan bukti identitas terbaru pada sesi ini.",
      passwordTab: "Kata Sandi",
      totpTab: "Kode TOTP",
      passkeyTab: "Passkey",
      passkeyHint: "Gunakan passkey terdaftar pada akun ini untuk memverifikasi.",
      passwordLabel: "Kata Sandi Akun",
      codeLabel: "Kode 6 Digit Authenticator",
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
      cardTitle: "Keamanan MFA TOTP (Persetujuan Berisiko Tinggi)",
      enabledBadge: "MFA Aktif",
      disabledBadge: "MFA Belum Aktif",
      description: "Diwajibkan untuk menyetujui kebijakan persetujuan berisiko tinggi pada entitas.",
      setupButton: "Siapkan Kunci TOTP",
      setupBusy: "Membuat kunci...",
      sharedKeyLabel: "Kunci Rahasia Authenticator (Base32)",
      codeLabel: "Kode 6 Digit Authenticator",
      codePlaceholder: "123456",
      verifyButton: "Verifikasi & Aktifkan MFA",
      verifyBusy: "Memverifikasi...",
      verifiedNotice: "MFA TOTP aktif untuk akun ini.",
      codeRequiredError: "Masukkan kode 6 digit dari aplikasi Authenticator.",
    },
    invitations: {
      heading: "Terima Undangan Organisasi",
      lead: "Masukkan token undangan sekali pakai dari Administrator Organisasi menggunakan akun email yang cocok.",
      cardTitle: "Aktivasi Undangan Entitas Hukum",
      tokenLabel: "Token Undangan",
      tokenPlaceholder: "Tempel token undangan di sini",
      submitButton: "Terima Undangan & Aktifkan Akses",
      submitBusy: "Memvalidasi undangan...",
      successTitle: "Undangan Diterima",
      successBody: "Keanggotaan dan izin entitas baru telah diaktifkan tanpa mengaktifkan ulang izin lama yang pernah dicabut.",
      enterGrantedEntity: "Masuk ke Entitas Sekarang",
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
      heading: "Direktori Ruang Kerja",
      lead: "Hanya tenant dan entitas hukum dengan keanggotaan serta izin aktif yang ditampilkan untuk akun Anda.",
      tenantCountLabel: "Tenant aktif",
      entityCountLabel: "Entitas diotorisasi",
      colCode: "Kode Entitas",
      colName: "Nama Entitas Hukum",
      colEntity: "Entitas Hukum",
      colNpwp: "NPWP",
      colFiscal: "Mata Uang & Zona Waktu",
      colFiscalProfile: "NPWP & Konteks Fiskal",
      colGrants: "Izin Aktif",
      colAction: "Tindakan",
      enterWorkspace: "Masuk Ruang Kerja",
      activeStatus: "Aktif",
      noNpwp: "Belum diisi",
      emptyTitle: "Belum Ada Ruang Kerja yang Diotorisasi",
      emptyBody:
        "Akun Anda terverifikasi, namun belum memiliki keanggotaan tenant maupun izin entitas hukum yang aktif. Akses bersifat ditolak secara default.",
      emptyIdentityRef: "Referensi Akun Terautentikasi",
      emptyGuidanceTitle: "Cara Memperoleh Akses Ruang Kerja",
      emptyGuidanceStep1: "Minta Administrator Organisasi membuat undangan pada menu Administrasi entitas untuk email akun Anda.",
      emptyGuidanceStep2: "Setelah menerima token undangan, buka halaman Terima Undangan untuk mengaktifkan akses entitas.",
      openInvitationCta: "Masukkan Token Undangan",
      devConsoleCta: "Konsol Pengembangan",
    },
    entitySheet: {
      backToDirectory: "Direktori Ruang Kerja",
      contextCardTitle: "Profil Entitas Hukum & Konteks Fiskal",
      fieldTenant: "Tenant Induk",
      fieldEntityCode: "Kode Entitas",
      fieldEntityName: "Nama Entitas Hukum",
      fieldNpwp: "NPWP Entitas",
      fieldCurrency: "Mata Uang Fungsional",
      fieldCountryTz: "Yurisdiksi & Zona Waktu",
      fieldEvaluatedAt: "Waktu Evaluasi (WIB)",
      permissionsCardTitle: "Izin Efektif & Kesiapan Modul",
      colModule: "Modul Operasional",
      colPermission: "Kode Izin",
      colReadiness: "Status Kesiapan",
      availableState: "Tersedia",
      permittedPlannedState: "Belum tersedia",
      notGrantedState: "Tidak memiliki akses",
      loadingEntity: "Memuat ruang kerja entitas terisolasi...",
      unavailableTitle: "Ruang Kerja Tidak Tersedia",
      unavailableBody:
        "Tenant atau entitas hukum yang diminta tidak ditemukan atau berada di luar otorisasi aktif akun Anda.",
      forbiddenTitle: "Izin Entitas Tidak Mencukupi",
      forbiddenBody:
        "Anda diotorisasi pada entitas ini, namun izin khusus yang diminta tidak tersedia pada penugasan Anda.",
      returnWorkspaces: "Kembali ke Direktori Ruang Kerja",
      moduleNames: {
        overview: "Ringkasan Entitas & Tata Kelola",
        partners: "Mitra Pemasok & Pelanggan",
        catalog: "Katalog Barang & Satuan UoM",
        approvals: "Kotak Masuk & Persetujuan Empat Mata",
        procurement: "Pengadaan (PO, GRN, Pemasok)",
        receiving: "Penerimaan di dermaga (tanpa valuasi)",
        returns: "Retur & Kredit Pemasok (SRN / RPA / SCN)",
        inventory: "Persediaan & Buku Besar Stok",
        payables: "Hutang Usaha (AP), Match 3-Arah & Selisih Harga",
        payments: "Pembayaran Pemasok, Kliring Keluar & Rekonsiliasi Bank",
        sales: "Penjualan & Penagihan",
        fulfillment: "Pemenuhan SO, Reservasi, Pick & Pengiriman",
        billing: "Penagihan Pelanggan, Pajak Keluaran & Piutang (AR)",
        receivables: "Penerimaan Pelanggan, Alokasi & Umur Piutang (AR Aging)",
        finance: "Keuangan, Pajak PPN/PPh & GL",
        reports: "Laporan Keuangan, Rekonsiliasi Kontrol & Tutup Buku",
        documents: "Dokumen Bukti, Antrean Pengecualian & Jejak Audit",
        admin: "Administrasi Organisasi, Undangan & Audit",
      },
    },
    approvals: {
      heading: "Kotak Masuk Persetujuan Empat Mata",
      lead: "Ajukan permintaan izin entitas atau putuskan permintaan tertunda secara independen. Pengaju tidak boleh menyetujui permintaannya sendiri.",
      requestCardTitle: "Ajukan Permintaan Izin Entitas",
      policyLabel: "Kebijakan Persetujuan",
      policyLabels: {
        SENSITIVE_ACCESS_CHANGE: "Perubahan akses sensitif",
        HIGH_RISK_PRIVILEGE_ESCALATION: "Peningkatan hak istimewa berisiko tinggi (MFA)",
        PURCHASE_ORDER_COMMITMENT: "Komitmen pesanan pembelian",
        SUPPLIER_BILL_POSTING: "Posting faktur pemasok",
        SUPPLIER_RETURN_AUTHORIZATION: "Otorisasi retur pemasok",
      },
      permissionLabel: "Izin yang Diminta",
      reasonLabel: "Justifikasi Operasional",
      reasonPlaceholder: "Contoh: Perlu akses stok Q4",
      submitButton: "Kirim Permintaan Persetujuan",
      submitBusy: "Mengirim permintaan...",
      casesCardTitle: "Daftar Kasus Persetujuan Entitas",
      emptyCases: "Belum ada kasus persetujuan pada entitas ini.",
      colCase: "Permintaan & Kebijakan",
      colRequester: "Pengaju & Pemutus",
      colPolicy: "Aturan Kebijakan",
      colStatus: "Status Keputusan",
      colDecisionAction: "Keputusan Independen",
      statusPending: "Menunggu Keputusan",
      statusApproved: "Disetujui",
      statusRejected: "Ditolak",
      selfApprovalNotice: "Aturan persetujuan independen: Anda adalah pengaju atau penerima manfaat kasus ini; persetujuan hanya dapat dilakukan oleh pemutus lain.",
      mfaRequiredTag: "Wajib MFA",
      reasonRequiredError: "Tuliskan justifikasi operasional sebelum mengirim permintaan.",
      decisionReasonPlaceholder: "Alasan persetujuan / penolakan...",
      decisionReasonRequired: "Tuliskan alasan keputusan sebelum menyetujui atau menolak.",
      mfaEnrollPrompt: "Kebijakan ini mewajibkan MFA TOTP aktif sebelum Anda dapat memutuskan permintaan.",
      mfaEnrollLink: "Aktifkan MFA di halaman Akun",
      decidedPrefix: "Diputuskan",
      approveButton: "Setujui",
      rejectButton: "Tolak",
      decidingBusy: "Memproses...",
      errors: {
        four_eyes_self_approval_forbidden: "Aturan Empat Mata melarang menyetujui permintaan Anda sendiri.",
        mfa_required: "Kebijakan ini mewajibkan akun pemutus mengaktifkan MFA TOTP terlebih dahulu.",
        case_already_decided: "Kasus persetujuan ini sudah diputuskan sebelumnya.",
      },
    },
    admin: {
      heading: "Administrasi Entitas, Undangan & Audit",
      lead: "Kelola anggota tenant, undangan sekali pakai, izin per entitas, log audit, dan pengiriman outbox.",
      outboxCardTitle: "Status Outbox Transaksional Tenant",
      outboxPending: "Tertunda",
      outboxProcessed: "Diproses",
      outboxFailed: "Gagal",
      dispatchOutboxButton: "Proses Antrean Outbox",
      dispatchBusy: "Memproses outbox...",
      membersCardTitle: "Anggota Tenant & Izin Entitas",
      colMember: "Pengguna & MFA",
      colMembershipState: "Status Keanggotaan",
      colGrants: "Izin Entitas Ini",
      colMemberActions: "Tindakan Administrasi",
      addPermissionLabel: "Tambah izin",
      grantButton: "Berikan",
      suspendButton: "Tangguhkan",
      revokeButton: "Cabut Akses",
      mfaActiveTag: "MFA Aktif",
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
      inviteCardTitle: "Undang Pengguna ke Entitas Ini",
      inviteEmailLabel: "Email Penerima",
      inviteEmailPlaceholder: "staf@demo.athera.local",
      inviteEmailRequiredError: "Masukkan alamat email penerima yang valid.",
      inviteRoleLabel: "Templat Peran",
      inviteExpiryLabel: "Masa Berlaku (Jam)",
      createInviteButton: "Buat Undangan",
      createInviteBusy: "Membuat undangan...",
      tokenCreatedTitle: "Token Undangan Sekali Pakai Dibuat",
      tokenCreatedNote: "Salin token atau tautan ini sekarang; server hanya menyimpan sidik jari token, bukan token itu sendiri:",
      copyTokenButton: "Salin Token",
      copiedTokenLabel: "Tersalin",
      openRedeemLink: "Buka halaman penukaran token",
      revokeInviteButton: "Cabut Undangan",
      colInviteEmail: "Email Undangan",
      colInviteRole: "Peran",
      colInviteStatus: "Status",
      colInviteExpiry: "Kedaluwarsa (WIB)",
      colInviteAction: "Tindakan",
      auditCardTitle: "Jejak Audit Entitas",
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
      heading: "Mitra Bisnis (Pemasok & Pelanggan)",
      lead: "Data induk mitra dipakai bersama per tenant, sedangkan kelayakan operasional dikunci per entitas hukum.",
      backToEntity: "Ringkasan Entitas",
      readOnlyNotice: "Mode baca saja: Anda dapat melihat data mitra namun tidak memiliki hak mengubahnya.",
      od07MetadataNotice: "Catatan: NPWP dan status PKP dicatat sebagai metadata master saja; perhitungan tarif PPN/PPh ditangani terpisah pada modul pajak.",
      filterCardTitle: "Cari & Saring Mitra Bisnis",
      searchLabel: "Cari Kode / Nama",
      searchPlaceholder: "Contoh: PT-DUAL-01 atau Mitra Niaga",
      roleFilterLabel: "Peran Mitra",
      roleFilterAll: "Semua Peran",
      roleFilterSupplier: "Pemasok",
      roleFilterCustomer: "Pelanggan",
      statusFilterLabel: "Status",
      statusFilterAll: "Semua Status",
      eligibleOnlyLabel: "Hanya layak di entitas ini",
      createCardTitle: "Daftarkan Mitra Bisnis Baru",
      codeLabel: "Kode Mitra",
      codePlaceholder: "PT-DAGANG-01",
      legalNameLabel: "Nama Badan Hukum",
      legalNamePlaceholder: "PT Dagang Serba Usaha Nusantara",
      displayNameLabel: "Nama Tampilan",
      displayNamePlaceholder: "Dagang Serba Usaha",
      rolesLabel: "Peran Transaksi",
      roleSupplierCheck: "Pemasok (Supplier)",
      roleCustomerCheck: "Pelanggan (Customer)",
      npwpLabel: "NPWP (Opsional)",
      npwpPlaceholder: "01.333.444.5-011.000",
      pkpLabel: "Metadata PKP",
      scopeModeLabel: "Cakupan Entitas",
      createButton: "Simpan Mitra Baru",
      createBusy: "Menyimpan mitra...",
      listCardTitle: "Daftar Mitra Bisnis Tenant",
      emptyList: "Tidak ada mitra yang sesuai dengan filter.",
      colCodeName: "Kode & Nama Mitra",
      colRoles: "Peran",
      colScopeTax: "Cakupan & Metadata PKP",
      colEligibility: "Kelayakan Entitas Aktif",
      colStatusAction: "Status & Rincian",
      inspectButton: "Kelola Rincian",
      viewDetailsButton: "Lihat Rincian",
      roleBothBadge: "Pemasok & Pelanggan",
      roleSupplierBadge: "Pemasok",
      roleCustomerBadge: "Pelanggan",
      supplierEligibleTag: "Bisa Beli (AP)",
      customerEligibleTag: "Bisa Jual (AR)",
      ineligibleTag: "Tidak Layak di Entitas Ini",
      detailCardTitle: "Rincian Mitra, Kontak & Kelayakan Entitas",
      deactivateButton: "Nonaktifkan Mitra",
      activateButton: "Aktifkan Kembali",
      scopeAllOption: "Semua Entitas Aktif",
      scopeRestrictedOption: "Entitas Terpilih Saja",
      updateScopeLabel: "Ubah Mode Cakupan",
      updateScopeButton: "Terapkan Mode Cakupan",
      contactsTitle: "Daftar Kontak Mitra",
      emptyContacts: "Belum ada kontak terdaftar untuk mitra ini.",
      contactNameLabel: "Nama Kontak",
      contactNamePlaceholder: "Dian Permata",
      contactRoleLabel: "Peran Kontak",
      contactEmailLabel: "Email Kontak",
      contactEmailPlaceholder: "dian@mitra.co.id",
      contactPhoneLabel: "Telepon",
      contactPhonePlaceholder: "+62-21-555-0199",
      contactPrimaryLabel: "Kontak utama",
      addContactButton: "Tambah Kontak",
      addContactBusy: "Menambah kontak...",
      profileTitle: "Kelayakan Entitas Hukum Saat Ini",
      profileSupplierCheck: "Izinkan sebagai Pemasok pada entitas ini",
      profileCustomerCheck: "Izinkan sebagai Pelanggan pada entitas ini",
      profileTermsLabel: "Termin Pembayaran (Hari)",
      profileNotesLabel: "Catatan Kebijakan Entitas",
      profileNotesPlaceholder: "Contoh: Pemasok resmi gudang Jakarta",
      saveProfileButton: "Simpan Profil Entitas",
      saveProfileBusy: "Menyimpan profil...",
      statusLabels: {
        ACTIVE: "Aktif",
        INACTIVE: "Nonaktif",
      },
      scopeLabels: {
        ALL_ENTITIES: "Semua Entitas",
        RESTRICTED_ENTITIES: "Terbatas per Entitas",
      },
      pkpLabels: {
        UNKNOWN: "Belum Diketahui",
        PKP: "PKP (Metadata)",
        NON_PKP: "Non-PKP",
      },
      contactRoleLabels: {
        COMMERCIAL: "Komersial / Sales",
        BILLING: "Penagihan / Pajak",
        RECEIVING_DISPATCH: "Gudang / Penerimaan",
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
        partner_role_incompatible: "Kelayakan entitas tidak boleh melampaui peran dasar mitra (Pemasok/Pelanggan).",
        concurrency_conflict: "Data mitra diubah pengguna lain. Muat ulang terlebih dahulu.",
        insufficient_entity_permission: "Anda tidak memiliki hak mengelola data mitra pada entitas ini.",
      },
    },
    catalog: {
      heading: "Katalog Barang & Satuan UoM",
      lead: "Kelola kamus satuan terukur, katalog barang tanpa saldo stok, faktor konversi desimal eksak, dan kelayakan per entitas.",
      backToEntity: "Ringkasan Entitas",
      readOnlyNotice: "Mode baca saja: Anda dapat melihat katalog namun tidak memiliki hak mengubahnya.",
      uomCardTitle: "Kamus Satuan Ukur (UoM)",
      uomCodeLabel: "Kode UoM",
      uomCodePlaceholder: "CTN",
      uomNameLabel: "Nama Satuan",
      uomNamePlaceholder: "Karton Induk",
      uomScaleLabel: "Skala Desimal",
      createUomButton: "Tambah Satuan",
      createUomBusy: "Menyimpan satuan...",
      scaleDiscreteHint: "0 = diskrit utuh (seperti PCS); 1–6 = kontinu (seperti KG)",
      createItemCardTitle: "Daftarkan Barang / Jasa Baru",
      itemCodeLabel: "Kode Barang",
      itemCodePlaceholder: "ITM-KRD-01",
      itemNameLabel: "Nama Barang / Jasa",
      itemNamePlaceholder: "Kardus Induk 60x40x40 cm",
      itemKindLabel: "Jenis Item",
      baseUomLabel: "Satuan Dasar (Base)",
      purchaseUomLabel: "Satuan Beli Default",
      salesUomLabel: "Satuan Jual Default",
      scopeModeLabel: "Cakupan Entitas",
      createItemButton: "Simpan Item Katalog",
      createItemBusy: "Menyimpan item...",
      filterCardTitle: "Cari & Saring Katalog",
      searchLabel: "Cari Kode / Nama Barang",
      searchPlaceholder: "Contoh: ITM-PKG-001 atau Karton",
      kindFilterLabel: "Jenis Item",
      kindFilterAll: "Semua Jenis",
      statusFilterLabel: "Status",
      statusFilterAll: "Semua Status",
      eligibleOnlyLabel: "Hanya diizinkan di entitas ini",
      listCardTitle: "Daftar Barang & Satuan Tenant",
      emptyList: "Tidak ada item katalog yang cocok dengan filter.",
      colItem: "Kode & Nama Item",
      colKind: "Jenis",
      colUoms: "Base · Beli · Jual",
      colEligibility: "Kebijakan Entitas",
      colAction: "Status & Rincian",
      inspectButton: "Kelola UoM & Kebijakan",
      viewItemButton: "Lihat UoM & Kebijakan",
      purchaseEligibleTag: "Beli Diizinkan",
      salesEligibleTag: "Jual Diizinkan",
      ineligibleTag: "Diblokir di Entitas Ini",
      detailCardTitle: "Konversi UoM Eksak & Kebijakan Entitas",
      deactivateButton: "Nonaktifkan Item",
      activateButton: "Aktifkan Kembali",
      toggleScopeButton: "Terapkan Mode Cakupan",
      conversionsTitle: "Aturan Konversi ke Satuan Dasar",
      baseImplicitNote: "Satuan dasar selalu bernilai faktor 1 secara implisit.",
      emptyConversions: "Belum ada satuan alternatif tambahan (menggunakan satuan dasar 1:1).",
      convUomLabel: "Satuan Sumber",
      convFactorLabel: "Faktor ke Satuan Dasar",
      convFactorPlaceholder: "24",
      addConvButton: "Simpan Konversi",
      addConvBusy: "Menyimpan...",
      converterTitle: "Uji Konversi Desimal Eksak",
      converterUomLabel: "Dari Satuan",
      converterQtyLabel: "Kuantitas Sumber",
      converterQtyPlaceholder: "3",
      convertButton: "Hitung ke Satuan Dasar",
      convertBusy: "Menghitung...",
      convertResultLabel: "Hasil Dasar Eksak",
      convertRoundTripLabel: "Balik ke Satuan Asal",
      policyTitle: "Kebijakan Penggunaan pada Entitas Ini",
      policyPurchaseCheck: "Izinkan Pengadaan (PO) pada entitas ini",
      policySalesCheck: "Izinkan Penjualan (SO) pada entitas ini",
      policyNotesLabel: "Catatan Kebijakan",
      policyNotesPlaceholder: "Contoh: Aktif untuk gudang Jakarta",
      savePolicyButton: "Simpan Kebijakan Entitas",
      savePolicyBusy: "Menyimpan kebijakan...",
      statusLabels: {
        ACTIVE: "Aktif",
        INACTIVE: "Nonaktif",
      },
      kindLabels: {
        STOCKED_GOOD: "Barang Stok",
        NON_STOCK_SERVICE: "Jasa Non-Stok",
      },
      lotPolicyLabel: "Kebijakan Pelacakan Lot / Batch",
      lotPolicyLabels: {
        NONE: "Tanpa Pelacakan Lot",
        OPTIONAL: "Lot Opsional",
        REQUIRED: "Lot Wajib",
      },
      updateLotPolicyButton: "Terapkan Kebijakan Lot",
      costingMethodLabel: "Metode penilaian persediaan",
      costingMovingAverage: "Rata-rata bergerak",
      costingFifo: "FIFO",
      costingStandard: "Biaya standar",
      costingMethodLocked: "Dikunci sejak mutasi bernilai pertama",
      applyCostingMethod: "Simpan metode",
      scopeLabels: {
        ALL_ENTITIES: "Semua Entitas",
        RESTRICTED_ENTITIES: "Terbatas per Entitas",
      },
      validation: {
        uomCodeRequired: "Masukkan kode UoM (1–16 karakter).",
        uomNameRequired: "Masukkan nama satuan ukur.",
        itemCodeRequired: "Masukkan kode barang (2–32 karakter).",
        itemNameRequired: "Masukkan nama barang.",
        factorInvalid: "Faktor konversi harus lebih besar dari nol.",
        quantityInvalid: "Masukkan kuantitas numerik lebih dari nol.",
      },
      errors: {
        duplicate_uom_code: "Kode satuan UoM sudah ada dalam tenant ini.",
        duplicate_item_code: "Kode item sudah digunakan dalam tenant ini.",
        base_uom_conversion_not_needed: "Satuan dasar selalu memiliki faktor konversi implisit 1.",
        fractional_discrete_base_quantity: "Kuantitas menghasilkan pecahan untuk satuan dasar diskrit (skala 0).",
        unsupported_uom_conversion: "Tidak ada konversi aktif antara item ini dan satuan tersebut.",
        concurrency_conflict: "Item diubah pengguna lain. Muat ulang terlebih dahulu.",
        insufficient_entity_permission: "Anda tidak memiliki hak mengelola katalog pada entitas ini.",
        unlotted_stock_prevents_required_lot_policy:
          "Saldo stok tanpa lot masih ada pada entitas aktif; kebijakan wajib lot ditolak.",
        non_stock_item_cannot_enable_lot_tracking: "Barang jasa non-stok tidak dapat mengaktifkan pelacakan lot.",
      },
    },
    finance: {
      heading: "Konfigurasi Keuangan & Jurnal Buku Besar",
      lead: "Bagan akun per entitas, periode fiskal, pemetaan subledger, kode pajak terkonfigurasi, dan posting jurnal seimbang yang tidak dapat diubah.",
      backToEntity: "Ringkasan Entitas",
      readOnlyNotice: "Mode baca saja: Anda dapat melihat data keuangan namun tidak dapat mengubah konfigurasi atau memposting jurnal.",
      governanceNotice: "Pemberitahuan kebijakan pajak dan periode: tarif pajak masih berupa template yang dapat dikonfigurasi dan penomoran periode menunggu peninjauan bersama penasihat pajak.",
      errorBlockedAccount: "Akun: {account}.",
      tabJournals: "Jurnal & Buku Besar",
      tabCoaMappings: "Bagan Akun & Pemetaan",
      tabPeriodsTax: "Periode Fiskal & Pajak",
      composerTitle: "Ajukan Jurnal Seimbang",
      draftBadge: "Draf — Belum Diposting",
      postingDateLabel: "Tanggal Posting",
      sourceKeyLabel: "Kunci Sumber",
      sourceKeyPlaceholder: "manual:jrn-2026-11-01",
      memoLabel: "Uraian Jurnal",
      memoPlaceholder: "Biaya operasional kantor Jakarta",
      lineAccountLabel: "Akun Posting",
      lineDescLabel: "Keterangan Baris",
      lineDescPlaceholder: "Detail pos",
      lineDebitLabel: "Debit (IDR)",
      lineCreditLabel: "Kredit (IDR)",
      addLineButton: "Tambah Baris",
      removeLineLabel: "Hapus Baris",
      totalDebitLabel: "Total Debit",
      totalCreditLabel: "Total Kredit",
      deltaLabel: "Selisih",
      balancedTag: "Seimbang (Siap Diajukan)",
      unbalancedTag: "Tidak Seimbang",
      postJournalButton: "Ajukan jurnal",
      postJournalBusy: "Mengajukan jurnal...",
      ledgerTitle: "Daftar Jurnal Tercatat",
      searchPlaceholder: "Cari nomor jurnal, uraian, atau kunci sumber",
      periodFilterAll: "Semua Periode",
      kindFilterAll: "Semua Jenis",
      emptyJournals: "Belum ada jurnal yang cocok dengan saringan.",
      colJournalNumber: "Nomor & Jenis",
      colDatePeriod: "Tanggal & Periode",
      colDescriptionSource: "Uraian & Sumber",
      colDebitCredit: "Debit / Kredit (IDR)",
      colStateAction: "Status & Rincian",
      linesUnitLabel: "baris",
      postedBadge: "Diposting",
      reversedBadge: "Telah Dibalik",
      reversalEntryBadge: "Jurnal Pembalik",
      manageButton: "Rincian & Pembalik",
      viewOnlyButton: "Lihat Baris & Sumber",
      detailTitle: "Rincian Baris & Sumber Jurnal",
      sourceTraceLabel: "Jejak Sumber",
      payloadHashLabel: "Hash Payload",
      viewOriginalJournalButton: "Lihat Jurnal Asal",
      viewReversalJournalButton: "Lihat Jurnal Pembalik",
      colLineAccount: "Akun",
      colLineMemo: "Keterangan",
      colLineDebit: "Debit (IDR)",
      colLineCredit: "Kredit (IDR)",
      reverseSectionTitle: "Pembalik Kompensasi",
      reverseDateLabel: "Tanggal Jurnal Pembalik",
      reverseReasonLabel: "Alasan Pembalikan Tertulis",
      reverseReasonPlaceholder: "Koreksi salah akun beban operasional",
      reverseButton: "Posting Jurnal Pembalik",
      reverseBusy: "Memproses pembalikan...",
      coaTitle: "Bagan Akun Entitas (Chart of Accounts)",
      addAccountTitle: "Tambah Akun GL Baru",
      accountCodeLabel: "Kode Akun",
      accountNameLabel: "Nama Akun",
      accountTypeLabel: "Tipe Akun",
      accountCategoryLabel: "Kategori",
      parentAccountLabel: "Akun Induk",
      noParentOption: "Tanpa Induk (Top Level)",
      allowPostingCheck: "Izinkan posting langsung (non-header)",
      controlAccountCheck: "Akun kontrol subledger",
      createAccountButton: "Simpan Akun GL",
      createAccountBusy: "Menyimpan akun...",
      headerGroupTag: "Grup Header",
      postableTag: "Bisa Posting",
      controlTag: "Kontrol",
      deactivateAccountButton: "Nonaktifkan",
      activateAccountButton: "Aktifkan",
      mappingsTitle: "Pemetaan Akun Subledger Wajib (13 Tujuan)",
      colPurpose: "Tujuan Posting",
      colMappedAccount: "Akun Terpetakan",
      colMappingAction: "Aksi",
      saveMappingButton: "Simpan",
      periodsTitle: "Periode Fiskal Entitas",
      addPeriodTitle: "Buka Periode Fiskal Baru",
      periodCodeLabel: "Kode Periode",
      fiscalYearLabel: "Tahun Fiskal",
      periodNumberLabel: "Periode Ke-",
      startDateLabel: "Tanggal Mulai",
      endDateLabel: "Tanggal Selesai",
      createPeriodButton: "Buka Periode Baru",
      createPeriodBusy: "Membuka periode...",
      periodCloseStripTitle: "Kontrol Penutupan Periode",
      dateRangeMobileLabel: "Rentang Tanggal",
      closePeriodNoteLabel: "Catatan Penutupan",
      closePeriodNotePlaceholder: "Tutup buku bulanan",
      closePeriodButton: "Tutup Periode",
      lockPeriodButton: "Kunci Keras",
      taxCodesTitle: "Matriks Kode Pajak Efektif-Tanggal",
      addTaxCodeTitle: "Tambah Kode Pajak Konfigurabel",
      taxCodeLabel: "Kode Pajak",
      taxNameLabel: "Nama Aturan Pajak",
      taxFamilyLabel: "Jenis Pajak",
      taxDirectionLabel: "Arah",
      taxTreatmentLabel: "Perlakuan",
      nominalRateLabel: "Tarif Nominal (%)",
      dppNumeratorLabel: "Pembilang DPP",
      dppDenominatorLabel: "Penyebut DPP",
      effectiveFromLabel: "Berlaku Sejak",
      taxAccountLabel: "Akun GL Pajak",
      noAccountOption: "Tidak tertaut langsung",
      requiresEvidenceCheck: "Wajib bukti dokumen pajak",
      requiresNpwpCheck: "Wajib NPWP lawan transaksi",
      taxNoteLabel: "Catatan Referensi Aturan",
      createTaxButton: "Simpan Kode Pajak",
      createTaxBusy: "Menyimpan pajak...",
      taxPreviewTitle: "Uji Evaluasi Pajak Eksplisit",
      selectTaxCodeOption: "— Pilih kode pajak secara eksplisit —",
      taxPreviewCodeLabel: "Pilih Kode Pajak (Wajib Eksplisit)",
      taxPreviewAmountLabel: "Nilai Bruto Transaksi (IDR)",
      taxPreviewDateLabel: "Tanggal Transaksi",
      taxPreviewNpwpCheck: "Lawan transaksi memiliki NPWP valid",
      taxPreviewEvidenceCheck: "Bukti dokumen (Faktur / Fasilitas) tersedia",
      taxPreviewButton: "Hitung Dasar & Pajak",
      taxPreviewBusy: "Menghitung...",
      taxPreviewBaseLabel: "Dasar Pengenaan Pajak (DPP)",
      taxPreviewTaxLabel: "Nominal Pajak",
      taxPreviewRateLabel: "Tarif Efektif",
      taxPreviewBlockedLabel: "Pemblokiran Kepatuhan",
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
        INVENTORY_ASSET: "Persediaan (Inventory Asset)",
        GRNI_CLEARING: "Akrual Penerimaan (GRNI)",
        AP_TRADE_CONTROL: "Utang Usaha (AP Control)",
        AR_TRADE_CONTROL: "Piutang Usaha (AR Control)",
        PURCHASE_PRICE_VARIANCE: "Selisih Harga Beli (PPV)",
        PPN_INPUT_TAX: "PPN Masukan",
        PPN_OUTPUT_TAX: "PPN Keluaran",
        PPH_WITHHOLDING_PAYABLE: "Utang Pemotongan PPh",
        BANK_OUTBOUND_CLEARING: "Kliring Bank Keluar",
        BANK_MAIN_OPERATING: "Kas / Bank Utama",
        SALES_REVENUE_DEFAULT: "Pendapatan Penjualan Default",
        COGS_DEFAULT: "HPP / Beban Pokok Default",
        RETAINED_EARNINGS: "Laba Ditahan",
        UNBILLED_RECEIVABLE: "Piutang Belum Ditagih",
        DEFERRED_REVENUE: "Pendapatan Diterima di Muka",
        PREPAID_EXPENSE: "Beban Dibayar di Muka",
        INTERCOMPANY_DUE_FROM: "Piutang Antar Entitas",
        INTERCOMPANY_DUE_TO: "Utang Antar Entitas",
      },
      accountCategoryLabels: {
        HEADER_GROUP: "Grup Header (Non-Posting)",
        UNBILLED_RECEIVABLE: "Piutang Belum Ditagih",
        DEFERRED_REVENUE: "Pendapatan Diterima di Muka",
        PREPAID_EXPENSE: "Beban Dibayar di Muka",
        INTERCOMPANY_DUE_FROM: "Piutang Antar Entitas",
        INTERCOMPANY_DUE_TO: "Utang Antar Entitas",
        CASH_BANK: "Kas & Bank",
        BANK_OUTBOUND_CLEARING: "Kliring Bank Keluar",
        ACCOUNTS_RECEIVABLE: "Piutang Usaha",
        INVENTORY_ASSET: "Persediaan",
        TAX_RECEIVABLE: "Pajak Masukan",
        GRNI_ACCRUAL: "Akrual GRNI",
        ACCOUNTS_PAYABLE: "Utang Usaha",
        TAX_PAYABLE: "Utang Pajak Keluaran",
        WITHHOLDING_TAX_PAYABLE: "Utang Pemotongan PPh",
        EQUITY_CAPITAL: "Modal / Ekuitas",
        SALES_REVENUE: "Pendapatan Penjualan",
        COGS_EXPENSE: "Beban Pokok Penjualan (HPP)",
        PURCHASE_PRICE_VARIANCE: "Selisih Harga Beli",
        OPERATING_EXPENSE: "Beban Operasional",
        GENERAL: "Umum",
      },
      taxFamilyLabels: {
        PPN: "PPN (Pajak Pertambahan Nilai)",
        PPH: "PPh (Pajak Penghasilan)",
      },
      taxDirectionLabels: {
        INPUT: "Masukan (Input)",
        OUTPUT: "Keluaran (Output)",
        WITHHOLDING: "Pemotongan (Withholding)",
      },
      taxTreatmentLabels: {
        STANDARD_TAXABLE: "Tarif Standar Kena Pajak",
        SPECIAL_DPP_11_12: "DPP Nilai Lain (11/12)",
        ZERO_RATED: "Tarif 0% / Ekspor",
        EXEMPT: "Dibebaskan PPN",
        NOT_COLLECTED_FACILITY: "Tidak Dipungut (Fasilitas Khusus)",
        WITHHOLDING_DEDUCTION: "Pemotongan PPh",
      },
      taxReviewLabels: {
        UNREVIEWED_CONFIGURABLE: "Template Konfigurabel (Menunggu Peninjauan)",
        REVIEWED_INTERNAL: "Ditinjau Internal",
      },
      fiscalYears: {
        title: "Tahun Buku",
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
        blocker_retained_earnings_unmapped: "Akun Laba Ditahan belum dipetakan",
      },
      journalRequests: {
        sectionTitle: "Permintaan jurnal",
        sectionLead: "Permintaan menunggu persetujuan orang lain sebelum jurnal diposting.",
        referenceLabel: "Referensi",
        referencePlaceholder: "JRN-MANUAL-2026-11-001",
        autoReverseLabel: "Tanggal pembalikan otomatis (opsional)",
        autoReverseHint: "Kosongkan bila jurnal ini tidak dibalik otomatis pada periode berikutnya.",
        adjustmentPeriodLabel: "Posting ke periode penyesuaian (31 Des)",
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
        accountNameRequired: "Masukkan nama akun GL.",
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
        unsupported_currency_mvp: "Saat ini posting GL MVP hanya mendukung mata uang fungsional entitas.",
        period_not_found_for_date: "Tidak ada periode fiskal yang mencakup tanggal posting tersebut.",
        period_closed: "Periode fiskal sudah ditutup atau dikunci dan menolak posting baru.",
        duplicate_posting_source_conflict: "Kunci sumber ini sudah digunakan pada jurnal dengan muatan berbeda.",
        account_not_postable: "Akun grup header atau non-posting tidak dapat menerima baris jurnal atau pemetaan.",
        account_inactive: "Akun GL berstatus nonaktif dan tidak boleh digunakan.",
        foreign_or_missing_account: "Akun GL tidak ditemukan dalam entitas hukum ini.",
        mapping_account_type_mismatch: "Tipe akun GL tidak sesuai dengan aturan tujuan pemetaan.",
        gl_account_code_conflict: "Kode akun GL sudah digunakan dalam entitas hukum ini.",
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
        insufficient_entity_permission: "Anda tidak memiliki izin keuangan yang diperlukan pada entitas ini.",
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
      pageTitle: "Pesanan Pembelian (PO), Revisi & Empat Mata",
      backToOverview: "Ringkasan Entitas",
      loadErrorTitle: "Gagal memuat modul Pengadaan & PO",
      retryButton: "Coba Muat Ulang",
      readOnlyBanner: "Mode baca saja: Anda dapat melihat data pengadaan namun tidak dapat membuat draf, revisi, atau memberikan persetujuan.",
      governanceNotice: "Kebijakan penerimaan: toleransi berlebih terkunci pada 0% (kuantitas tepat) dan setiap pengajuan wajib disetujui oleh pejabat independen.",
      tabListLabel: "Navigasi Pesanan Pembelian",
      tabs: {
        list: "Daftar & Rincian PO",
        editor: "Buat & Edit Draf PO",
      },
      searchPlaceholder: "Cari nomor PO / draf / tujuan...",
      allStatusesOption: "Semua Status PO",
      poListHeading: "Daftar Pesanan Pembelian Entitas",
      emptyList: "Belum ada Pesanan Pembelian yang cocok dengan filter entitas ini.",
      colPoNumber: "Nomor PO / Draf",
      colSupplier: "Pemasok & Tujuan",
      colDates: "Tanggal & Termin",
      colRevision: "Revisi",
      colTotals: "Total & Basis Qty",
      colStatus: "Status & Penerimaan",
      colAction: "Rincian",
      orderDateShort: "Tgl Order",
      expectedDateShort: "Estimasi Tiba",
      revisionPrefix: "Rev",
      openDraftBadge: "Ada revisi terbuka",
      openQtySuffix: "terbuka",
      manageActionButton: "Kelola & Revisi",
      pendingSelfActionButton: "Pantau Status",
      reviewActionButton: "Tinjau & Putuskan",
      readOnlyActionButton: "Lihat Rincian & Riwayat",
      selectPoPrompt: "Pilih baris Pesanan Pembelian di atas untuk melihat snapshot revisi, perbandingan diff perubahan, dan kontrol komitmen.",
      detailHeadingPrefix: "Rincian Pesanan Pembelian",
      snapshotHashLabel: "Hash Snapshot:",
      destinationLabel: "Tujuan Pengiriman:",
      termsLabel: "Termin Pembayaran:",
      termsDaysSuffix: "hari",
      toleranceLabel: "Kebijakan Toleransi:",
      createdByLabel: "Dibuat oleh pengguna:",
      submittedByLabel: "Diajukan empat mata oleh:",
      decidedByLabel: "Keputusan persetujuan oleh:",
      changeReasonLabel: "Alasan Perubahan Revisi:",
      notesLabel: "Catatan Komersial:",
      commitmentHeading: "Ringkasan Komitmen Penerimaan (Tanpa Posting Stok)",
      orderedBaseLabel: "Total Dipesan (Disetujui)",
      acceptedBaseLabel: "Diterima Bernilai",
      remainingOpenLabel: "Sisa Komitmen Terbuka",
      receivingProgressLabel: "Progres Penerimaan",
      downstreamRefsLabel: "Referensi Hilir Terhubung:",
      revisionHistoryLabel: "Riwayat Versi Snapshot PO",
      frozenBadge: "Snapshot Beku Permanen",
      editableBadge: "Draf Dapat Diedit",
      lineTableHeading: "Baris Item & Snapshot Pajak",
      colLineNo: "#",
      colItem: "Kode & Nama Item",
      colQtyUom: "Qty & Satuan Order",
      colBaseConversion: "Konversi Unit Dasar",
      colUnitPrice: "Harga Satuan",
      colTax: "Pajak",
      colLineTotal: "Subtotal Baris",
      subtotalLabel: "Subtotal DPP Komersial:",
      ppnTotalLabel: "Total PPN Masukan:",
      whtTotalLabel: "Estimasi PPh Pemotongan:",
      grandTotalLabel: "Total Komitmen Bruto (Grand Total):",
      diffHeading: "Perbandingan Perubahan Revisi",
      diffHeaderTitle: "Perubahan Header Komersial",
      diffLinesTitle: "Perbandingan Baris Item (per Kunci Silsilah)",
      diffTotalDeltaLabel: "Selisih Nilai Bruto:",
      diffBaseQtyDeltaLabel: "Selisih Qty Dasar:",
      diffNoHeaderChanges: "Tidak ada perubahan kolom header komersial dibanding revisi acuan.",
      colDiffLineKey: "Kunci Baris",
      colDiffChange: "Status Ubah",
      colDiffPrevious: "Nilai Acuan Sebelumnya",
      colDiffCurrent: "Nilai Revisi Ini",
      colDiffSubtotal: "Perubahan Subtotal",
      stickyBarHeading: "Panel Kontrol Komitmen & Persetujuan Empat Mata",
      selfApprovalBlockedBanner: "Kontrol persetujuan independen: Anda adalah pengaju revisi ini sehingga tombol persetujuan dikunci otomatis. Minta pejabat penyetuju independen lain untuk memutuskan.",
      pendingApprovalNote: "Revisi telah dibekukan permanen menunggu keputusan persetujuan empat mata.",
      decisionReasonLabel: "Catatan Keputusan Persetujuan / Penolakan",
      decisionReasonPlaceholder: "Harga & termin diverifikasi",
      approveRevisionButton: "Setujui Revisi PO",
      approveRevisionBusy: "Menyetujui...",
      rejectRevisionButton: "Tolak Revisi",
      rejectRevisionBusy: "Menolak...",
      editDraftButton: "Lanjut Edit Draf",
      submitRevisionButton: "Bekukan & Ajukan Persetujuan",
      submitRevisionBusy: "Mengajukan...",
      amendmentHeading: "Buat Revisi Baru dari PO Disetujui",
      amendmentReasonLabel: "Alasan Revisi / Perubahan Termin",
      amendmentReasonPlaceholder: "Alasan penyesuaian harga / qty",
      createAmendmentButton: "Buat Draf Revisi Baru",
      createAmendmentBusy: "Membuat Revisi...",
      shortCloseHeading: "Tutup Sisa Komitmen Resmi (Short-Close)",
      closeReasonLabel: "Alasan Penutupan Komitmen",
      closeReasonPlaceholder: "Contoh: Sisa barang dibatalkan supplier berdasarkan kesepakatan",
      shortCloseButton: "Tutup Sisa Komitmen (Short-Close)",
      shortCloseBusy: "Menutup...",
      cancelPoHeading: "Batalkan Pesanan Pembelian (Tanpa Penerimaan)",
      cancelReasonLabel: "Alasan Pembatalan PO",
      cancelReasonPlaceholder: "Contoh: Dibatalkan sebelum ada kedatangan gudang",
      cancelPoButton: "Batalkan PO",
      cancelPoBusy: "Membatalkan...",
      cancelBlockedNote: "PO sudah memiliki referensi penerimaan/hilir dan tidak boleh dibatalkan atau dihapus; gunakan Penutupan Sisa Komitmen (Short-Close).",
      terminalPoControlNote: "Komitmen pesanan pembelian ini sudah berada pada status akhir (Ditutup / Dibatalkan); snapshot revisi terkunci permanen dan tidak ada tindakan perubahan lebih lanjut.",
      editorCreateTitle: "Susun Draf Pesanan Pembelian Baru",
      editorEditDraftTitle: "Ubah Draf Revisi Pesanan Pembelian",
      supplierLabel: "Pemasok Layak Entitas",
      selectSupplierOption: "— Pilih Pemasok Aktif —",
      orderDateLabel: "Tanggal Order",
      expectedDateLabel: "Estimasi Tiba",
      destinationInputLabel: "Tujuan Pengiriman (Gudang / Lokasi)",
      destinationPlaceholder: "Gudang Pusat Jakarta",
      termsInputLabel: "Termin Pembayaran (Hari)",
      toleranceSelectLabel: "Kebijakan Toleransi Lebih",
      editorNotesLabel: "Catatan Komersial PO",
      editorNotesPlaceholder: "Instruksi pengiriman, syarat garansi, atau referensi penawaran",
      editorChangeReasonLabel: "Alasan Perubahan Revisi",
      editorChangeReasonPlaceholder: "Ringkas perubahan harga, qty, atau jadwal pengiriman",
      linesSectionHeading: "Daftar Baris Pembelian (Konversi UoM & Pajak Eksplisit)",
      addLineButton: "Tambah Baris Item",
      removeLineButton: "Hapus Baris",
      lineItemLabel: "Item Katalog",
      selectItemOption: "— Pilih Item Layak Beli —",
      lineUomLabel: "Satuan Beli (UoM)",
      lineQtyLabel: "Kuantitas Order",
      linePriceLabel: "Harga Satuan (IDR)",
      lineTaxLabel: "Kode Pajak",
      noTaxOption: "Tanpa Pajak",
      lineDescLabel: "Keterangan Baris",
      lineDescPlaceholder: "Detail pos atau ukuran kemasan",
      linePreviewBasePrefix: "Basis Stok:",
      linePreviewTaxPrefix: "Pajak:",
      od01NoticeLine: "Toleransi kelebihan kirim dikunci 0% pada setiap baris.",
      saveDraftOnlyButton: "Simpan sebagai Draf",
      saveAndSubmitButton: "Simpan & Ajukan Persetujuan",
      editorBusy: "Memproses PO...",
      cancelEditorButton: "Kembali ke Daftar PO",
      poStatusLabels: {
        DRAFT: "Draf",
        PENDING_APPROVAL: "Menunggu Persetujuan",
        APPROVED: "Disetujui",
        CLOSED: "Ditutup",
        CANCELLED: "Dibatalkan",
      },
      revisionStatusLabels: {
        DRAFT: "Draf",
        PENDING_APPROVAL: "Menunggu Persetujuan",
        APPROVED: "Disetujui",
        REJECTED: "Ditolak",
        SUPERSEDED: "Digantikan",
        CANCELLED: "Dibatalkan",
      },
      receivingProgressLabels: {
        NOT_APPLICABLE: "Belum Berlaku",
        NOT_RECEIVED: "Belum Diterima",
        PARTIALLY_RECEIVED: "Diterima Sebagian",
        FULLY_RECEIVED: "Lengkap Diterima",
        SHORT_CLOSED: "Ditutup Cepat (Short-Close)",
      },
      diffChangeLabels: {
        ADDED: "Ditambahkan",
        MODIFIED: "Diubah",
        REMOVED: "Dihapus",
        UNCHANGED: "Tetap",
      },
      headerFieldLabels: {
        supplier: "Pemasok",
        orderDate: "Tanggal Order",
        expectedDeliveryDate: "Estimasi Tiba",
        deliveryDestination: "Tujuan Pengiriman",
        paymentTermsDays: "Termin (Hari)",
      },
      itemKindLabels: {
        STOCKED_GOOD: "Barang Persediaan",
        NON_STOCK_SERVICE: "Jasa / Non-Stok",
      },
      validation: {
        supplierRequired: "Pilih pemasok aktif yang layak untuk entitas ini.",
        orderDateRequired: "Tentukan tanggal pesanan pembelian.",
        expectedDateBeforeOrder: "Tanggal estimasi tiba tidak boleh sebelum tanggal order.",
        destinationRequired: "Masukkan gudang atau alamat tujuan pengiriman.",
        paymentTermsInvalid: "Termin pembayaran harus bilangan bulat antara 0 dan 365 hari.",
        linesRequired: "Tambahkan minimal satu baris item pembelian yang valid.",
        lineItemRequired: "Setiap baris harus memilih item katalog.",
        lineQtyInvalid: "Kuantitas pembelian harus lebih besar dari nol.",
        linePriceInvalid: "Harga satuan harus lebih besar dari nol.",
        decisionReasonRequired: "Tuliskan alasan persetujuan atau penolakan empat mata.",
        amendmentReasonRequired: "Tuliskan alasan pembuatan revisi baru.",
        closeReasonRequired: "Tuliskan alasan penutupan sisa komitmen PO.",
        cancelReasonRequired: "Tuliskan alasan pembatalan PO.",
      },
      errors: {
        supplier_not_eligible_for_entity: "Pemasok nonaktif atau dibatasi agar tidak digunakan pada entitas hukum ini.",
        item_not_eligible_for_entity_purchase: "Item tidak aktif atau tidak diizinkan untuk pembelian di entitas ini.",
        unsupported_uom_conversion: "Satuan beli tidak memiliki konversi aktif untuk item yang dipilih.",
        fractional_discrete_base_quantity: "Kuantitas satuan dasar diskrit menghasilkan pecahan desimal yang tidak diizinkan.",
        od01_overdelivery_tolerance_blocked: "Toleransi lebih atau kelebihan kirim tanpa batas diblokir sampai kebijakannya disetujui.",
        four_eyes_self_approval_forbidden: "Persetujuan independen melarang pengaju menyetujui atau memutuskan revisinya sendiri.",
        approval_already_decided: "Permintaan persetujuan revisi PO ini sudah diputuskan sebelumnya.",
        po_revision_frozen_immutable: "Snapshot revisi sudah dibekukan permanen; buat revisi baru untuk mengubah ketentuan.",
        po_has_downstream_references: "PO sudah memiliki referensi hilir dan tidak dapat dibatalkan; gunakan Short-Close.",
        po_has_open_revision_before_close: "Putuskan atau tutup revisi terbuka sebelum menutup sisa komitmen PO.",
        po_open_revision_exists: "Sudah ada revisi draf atau menunggu persetujuan yang masih terbuka pada PO ini.",
        duplicate_po_number: "Nomor PO tersebut sudah terdaftar pada entitas hukum ini.",
        po_delete_forbidden: "Dokumen PO tidak boleh dihapus dari basis data; gunakan Batal atau Short-Close.",
        counterparty_npwp_required_for_rate: "Kode pajak terpilih mewajibkan NPWP pemasok yang valid.",
        tax_code_not_effective_on_date: "Kode pajak tidak aktif pada tanggal order yang dipilih.",
        insufficient_entity_permission: "Anda tidak memiliki izin pengadaan atau persetujuan yang diperlukan di entitas ini.",
      },
    },
    receiving: {
      pageTitle: "Penerimaan di Dermaga & Penerimaan Stok Bernilai",
      backToOverview: "Ringkasan Entitas",
      loadErrorTitle: "Gagal memuat modul Penerimaan Dermaga",
      retryButton: "Muat Ulang Data",
      readOnlyBanner:
        "Mode baca saja: Akun Anda dapat memantau dokumen kedatangan dan riwayat pemeriksaan dermaga tanpa izin pencatatan atau pelepasan.",
      gateOneZeroValuationBanner:
        "Penerimaan di dermaga tidak bernilai: kedatangan fisik, penahanan, penolakan, dan pelepasan dermaga tidak mencatat nilai persediaan maupun jurnal buku besar.",
      od01PolicyBanner:
        "Toleransi kelebihan kirim terkunci 0%. Kuantitas melebihi komitmen PO yang disetujui ditahan di dermaga dan diblokir dari pelepasan sampai amandemen PO disetujui.",
      tabListLabel: "Navigasi Penerimaan Dermaga",
      tabs: {
        ledger: "Buku Penerimaan Dermaga",
        arrival: "Catat Kedatangan di Dermaga",
      },
      stats: {
        totalReceipts: "Total GRN",
        deliveredBase: "Diterima Fisik (Dasar)",
        heldBase: "Ditahan / Perlu Cek",
        releasedBase: "Siap diterima sebagai stok",
        rejectedBase: "Ditolak Tanpa Nilai",
        linkedGlJournals: "Jurnal GL / GRNI Terbentuk",
      },
      filterSearchLabel: "Cari GRN, PO, Surat Jalan, Pemasok",
      filterSearchPlaceholder: "Cari GRN, PO, Surat Jalan...",
      filterStatusLabel: "Filter Status GRN",
      allStatusesOption: "Semua Status",
      refreshButton: "Segarkan",
      registerCardTitle: "Daftar Kedatangan & Kustodi Dermaga",
      emptyLedgerTitle: "Belum Ada Penerimaan Dermaga",
      emptyLedgerBody:
        "Belum ada dokumen penerimaan fisik pada entitas ini. Catat kedatangan PO yang telah disetujui pada tab Catat Kedatangan di Dermaga.",
      colReceipt: "Nomor GRN & Surat Jalan",
      colPoAndSupplier: "PO Disetujui & Pemasok",
      colStationAndDate: "Dermaga & Tgl Tiba",
      colQuantities: "Ringkasan Kuantitas (Dasar)",
      colStatus: "Status Kedatangan",
      colAction: "Tindakan",
      openDetailButton: "Inspeksi",
      activeDetailButton: "Sedang Dibuka",
      arrivalCardTitle: "Catat Kedatangan Fisik di Dermaga",
      arrivalNoEligiblePosTitle: "Tidak Ada PO Disetujui yang Layak Diterima",
      arrivalNoEligiblePosBody:
        "Penerimaan di dermaga hanya terbuka bagi PO dengan revisi yang telah disetujui serta memiliki baris barang persediaan.",
      arrivalOpenPoModuleHint: "Pastikan PO telah disetujui pada menu Pengadaan terlebih dahulu.",
      poSelectorLabel: "Pilih PO Disetujui",
      poSelectorPlaceholder: "Pilih PO yang dikirim pemasok...",
      deliveryNoteLabel: "Nomor Surat Jalan Pemasok",
      deliveryNotePlaceholder: "Contoh: SJ-2026-1118-01",
      receivedDateLabel: "Tanggal Kedatangan",
      receivingStationLabel: "Dermaga / Stasiun Penerimaan",
      receivingStationPlaceholder: "Contoh: Dermaga Utama Jakarta · Pintu 2",
      vehicleRefLabel: "Kendaraan / Nomor Segel (Opsional)",
      vehicleRefPlaceholder: "Contoh: B 9104 UX · Segel A-09",
      documentRefLabel: "Referensi Dokumen Surat Jalan (Opsional)",
      documentRefPlaceholder: "Contoh: SCAN-SJ-001.pdf",
      arrivalNotesLabel: "Catatan Kedatangan Dermaga (Opsional)",
      arrivalNotesPlaceholder: "Contoh: Kedatangan parsial gelombang 1, segel baik",
      arrivalLinesHeading: "Baris Barang PO & Kuantitas Tiba di Dermaga",
      colPoLine: "Baris & Item Stok",
      colOrderedRemaining: "Komitmen & Sisa PO",
      colDeliveredQty: "Tiba Fisik & Satuan UoM",
      colArrivalFlags: "Penanda Awal & Alasan",
      deliveredQtyPlaceholder: "0",
      uomSelectLabel: "Satuan UoM",
      flagForInspectionLabel: "Tahan sementara untuk pemeriksaan fisik awal di dermaga",
      discrepancyReasonLabel: "Kode Alasan Selisih / Kondisi",
      discrepancyNotesPlaceholder: "Catatan selisih atau kerusakan kemasan...",
      conditionEvidencePlaceholder: "Ref bukti foto / berita acara...",
      arrivalConvertedBasePrefix: "Konversi satuan dasar",
      arrivalOd01ExcessPreview:
        "Peringatan kelebihan kirim: total tiba melebihi sisa komitmen PO sebesar {excess} {uom}. Bagian berlebih harus ditahan di dermaga atau ditolak tanpa nilai saat pemeriksaan.",
      submitArrivalButton: "Catat Kedatangan di Dermaga (Tanpa Valuasi)",
      submitArrivalBusy: "Menyimpan kedatangan...",
      arrivalSuccessPrefix: "Penerimaan dermaga berhasil dicatat:",
      arrivalReplaySuffix: "(Pengulangan aman — tidak ada duplikasi)",
      detailCardTitle: "Rincian GRN & Pemeriksaan Kustodi Dermaga",
      loadingDetail: "Memuat rincian penerimaan...",
      selectReceiptPromptTitle: "Pilih Dokumen GRN",
      selectReceiptPromptBody:
        "Pilih baris pada Daftar Kedatangan Dermaga untuk melihat komposisi kuantitas dasar, melakukan pemeriksaan fisik, dan mengaudit riwayat pelepasan ke penerimaan bernilai.",
      fieldReceiptNumber: "Nomor Penerimaan (GRN)",
      fieldPoRef: "Referensi PO Terkunci",
      fieldSupplier: "Pemasok Snapshot",
      fieldDeliveryNote: "Nomor Surat Jalan",
      fieldStation: "Dermaga & Tanggal",
      fieldVehicleRef: "Kendaraan / Segel",
      fieldDocumentRef: "Dokumen Bukti",
      fieldFinancialPosting: "Dampak Akuntansi Kedatangan",
      noGlPostingBadge: "Tanpa Posting GL / GRNI",
      fieldReceivedBy: "Dicatat Oleh",
      fieldLineCustody: "Kustodi & Konservasi Kuantitas per Baris Barang",
      colCustodyLine: "Baris Barang & UoM",
      colBaseSplit: "Tiba / Menunggu / Ditahan / Dirilis / Ditolak",
      colValuedAccepted: "Diterima Bernilai",
      colOd01Excess: "Batas & Kelebihan Kirim",
      dockCheckFormHeading: "Perbarui Pemeriksaan & Disposisi Dermaga",
      dockCheckReadOnlyNote:
        "Akun Anda berada dalam mode baca saja sehingga perubahan disposisi kustodi tidak tersedia.",
      conservationFormulaLabel: "Hukum Konservasi (Pending + Held + Released + Rejected)",
      conservationBalancedTag: "Seimbang dengan Fisik Tiba",
      conservationMismatchTag: "Harus Sama dengan Total Tiba",
      od01CapLabel: "Batas Maksimum Rilis PO",
      excessDeliveryLabel: "Kelebihan kirim",
      od01CapExceededTag: "Melebihi batas PO — wajib ditahan atau amandemen PO terlebih dahulu",
      presetReleaseWithinCap: "Lepas Sesuai Batas PO",
      presetHoldAll: "Tahan Semua",
      presetRejectAll: "Tolak Tanpa Nilai",
      pendingQtyLabel: "Menunggu Cek (Pending)",
      heldQtyLabel: "Ditahan Dermaga (Held)",
      releasedQtyLabel: "Siap Diterima sebagai Stok",
      rejectedQtyLabel: "Ditolak Tanpa Nilai (Rejected)",
      inspectionNotesLabel: "Catatan Pemeriksaan Dermaga",
      inspectionNotesPlaceholder: "Contoh: 4 PCS kemasan penyok ditolak; 20 PCS lolos fisik",
      evidenceRefLabel: "Referensi Bukti / Berita Acara (Opsional)",
      evidenceRefPlaceholder: "Contoh: BA-QC-019",
      submitDockCheckButton: "Simpan Hasil Pemeriksaan Dermaga",
      submitDockCheckBusy: "Memperbarui kustodi...",
      dockCheckSuccessBanner: "Status kustodi dermaga dan jejak audit berhasil diperbarui tanpa posting GL.",
      historyCardTitle: "Riwayat Pemeriksaan Dermaga",
      emptyHistoryBody: "Belum ada catatan pemeriksaan lanjutan setelah kedatangan awal.",
      colCheckedAt: "Waktu Pemeriksaan (WIB)",
      colTransition: "Transisi Status Kustodi",
      colSplitSnapshot: "Snapshot Pembagian (Dasar)",
      colReasonAndActor: "Alasan, Catatan & Pemeriksa",
      receiptStatusLabels: {
        ARRIVED: "Tiba di Dermaga",
        IN_DOCK_INSPECTION: "Dalam Pemeriksaan Dermaga",
        RELEASED_FOR_ACCEPTANCE: "Siap diterima sebagai stok",
        PARTIALLY_ACCEPTED: "Sebagian Diterima (Bernilai)",
        VALUED_ACCEPTED: "Diterima & Divaluasi",
        FULLY_REJECTED_UNVALUED: "Ditolak Penuh (Tanpa Nilai)",
      },
      custodyStatusLabels: {
        ARRIVED: "Tiba di Dermaga",
        DOCK_CHECK_PENDING: "Menunggu Cek Fisik",
        DOCK_HELD: "Ditahan di Dermaga",
        DOCK_REJECTED: "Ditolak Tanpa Nilai",
        DOCK_RELEASED: "Siap diterima sebagai stok",
      },
      discrepancyReasonLabels: {
        NONE: "Sesuai / Tanpa Selisih",
        DAMAGED_PACKAGING: "Kemasan Rusak / Penyok",
        WET_OR_DEFECTIVE_GOODS: "Barang Basah / Cacat Fisik",
        OVERDELIVERY_OD01_HOLD: "Kelebihan kirim ditahan di dermaga",
        WRONG_ITEM_OR_SPEC: "Barang / Spesifikasi Tidak Sesuai",
        MISSING_SUPPLIER_DOCS: "Dokumen Pemasok Tidak Lengkap",
      },
      defaultReceivingStation: "Dermaga Utama",
      hashPrefix: "Hash:",
      remainingCapPrefix: "Sisa batas",
      capPrefix: "Batas",
      discrepancyNotesLabel: "Catatan Selisih / Kemasan (Opsional)",
      conditionEvidenceLabel: "Ref Bukti / Foto (Opsional)",
      splitCodes: {
        delivered: "Tiba",
        pending: "Cek",
        held: "Tahan",
        released: "Rilis",
        rejected: "Tolak",
      },
      stockStatusLabels: {
        UNRESTRICTED: "Stok Bebas Pakai (Unrestricted)",
        QUALITY_INSPECTION: "Karantina Inspeksi Mutu (QI)",
        BLOCKED: "Stok Diblokir (Blocked)",
      },
      gate2: {
        sectionTitle: "Penerimaan Stok Bernilai — Valuasi Rata-Rata Bergerak & GRNI",
        od04Notice:
          "Penerimaan bernilai memposting Dr Persediaan / Cr GRNI dalam satu transaksi dan menghitung ulang biaya rata-rata bergerak secara presisi.",
        readOnlyPermissionNote:
          "Akun Anda belum memiliki izin receiving.accept pada entitas ini; pratinjau valuasi tersedia dalam mode baca.",
        acceptanceDateLabel: "Tanggal Posting Penerimaan Bernilai",
        stockStatusLabel: "Status Ketersediaan Stok Tujuan",
        notesLabel: "Catatan Penerimaan Bernilai (Opsional)",
        notesPlaceholder: "Contoh: Batch 2 diterima di gudang utama",
        colItem: "Baris & Barang (Satuan Dasar)",
        colReleasedRemaining: "Sisa Rilis Dermaga",
        colAcceptQty: "Kuantitas Diterima (Dasar)",
        previewButton: "Hitung Pratinjau Valuasi & GL",
        previewBusy: "Menghitung pratinjau...",
        confirmButton: "Konfirmasi Penerimaan Bernilai",
        confirmBusy: "Memposting Persediaan & GRNI...",
        previewStaleNotice:
          "Angka atau tanggal berubah. Hitung ulang pratinjau sebelum melakukan posting permanen.",
        previewCardTitle: "Pratinjau Dampak Rata-Rata Bergerak & Jurnal GL",
        colPrevCost: "Saldo / HPP Sebelum",
        colProjectedCost: "Saldo / HPP Proyeksi",
        colAcceptedAmt: "Nilai Diterima (IDR)",
        journalPreviewTitle: "Pratinjau Entri Jurnal Seimbang (Dr / Cr)",
        sideLabels: {
          DEBIT: "Debit",
          CREDIT: "Kredit",
        },
        blockedHeading: "Posting Diblokir (Aturan Valuasi / Periode / Kustodi)",
        successPrefix: "Penerimaan bernilai diposting permanen:",
        replaySuffix: "(Pengulangan aman tanpa duplikasi stok atau jurnal.)",
        openInventoryLink: "Lihat di Persediaan & Valuasi",
        linkedSectionTitle: "Riwayat Penerimaan Bernilai pada GRN Ini",
        emptyLinked: "Belum ada penerimaan bernilai pada dokumen kedatangan ini.",
        colAcceptanceRef: "Nomor Penerimaan & Tanggal",
        colLinkedRefs: "Referensi Mutasi, GRNI & Jurnal GL",
        colAcceptedTotal: "Kuantitas & Nilai (IDR)",
        gate1GlBadgePrefix: "Jurnal dermaga:",
        glBadgePrefix: "Jurnal penerimaan bernilai:",
        locationLabel: "Lokasi Penyimpanan Tujuan (Opsional)",
        locationAutoOption: "Lokasi Bawaan Sesuai Status Stok",
        lotNumberLabel: "Nomor Lot / Batch",
        lotNumberPlaceholder: "Contoh: LOT-JKT-2611-01",
        lotRequiredBadge: "Lot Wajib",
        lotDisabledNote: "Tanpa pelacakan lot",
        expiryDateLabel: "Tanggal Kedaluwarsa (Opsional)",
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
        foreign_or_missing_purchase_order: "PO tidak ditemukan pada entitas hukum ini.",
        po_not_eligible_for_receiving: "PO tidak memenuhi syarat penerimaan (harus berstatus disetujui dan terbuka).",
        duplicate_supplier_delivery_note:
          "Nomor Surat Jalan tersebut sudah terdaftar untuk pemasok yang sama di entitas ini.",
        po_line_not_in_current_approved_revision:
          "Salah satu baris PO tidak ada pada revisi PO yang sedang disetujui.",
        unsupported_uom_conversion: "Satuan pengiriman tidak memiliki konversi UoM aktif pada item ini.",
        fractional_discrete_base_quantity:
          "Item satuan diskrit tidak mengizinkan kuantitas dasar pecahan.",
        od01_overdelivery_release_blocked:
          "Pelepasan melebihi sisa komitmen PO yang disetujui diblokir. Tahan kelebihan di dermaga atau lakukan amandemen PO terlebih dahulu.",
        dock_quantity_conservation_mismatch:
          "Hukum konservasi gagal: Menunggu + Ditahan + Dirilis + Ditolak harus sama dengan fisik tiba.",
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
          "Pemetaan akun GL Kliring GRNI (2110) belum dikonfigurasi pada modul Keuangan.",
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
        location_not_found: "Lokasi gudang tidak ditemukan pada entitas ini.",
        location_inactive: "Lokasi gudang yang dipilih sedang nonaktif.",
      },
    },
    inventory: {
      pageTitle: "Persediaan, Valuasi Rata-Rata Bergerak & Akrual GRNI",
      backToOverview: "Ringkasan Entitas",
      loadErrorTitle: "Gagal memuat buku besar persediaan entitas",
      retryButton: "Muat Ulang Data Persediaan",
      od04PolicyBanner:
        "Aturan valuasi: setiap barang dihitung dengan rata-rata bergerak per entitas (IDR); stok inspeksi mutu & blokir tetap dinilai di buku besar namun bersaldo tersedia nol untuk pemenuhan.",
      od10PolicyBanner:
        "Aturan stok: saldo negatif dan reservasi melebihi saldo bebas pakai ditolak tegas; pemindahan lokasi dan disposisi inspeksi mutu menjaga nilai buku tetap utuh tanpa jurnal baru.",
      tabListLabel: "Tampilan modul persediaan",
      tabs: {
        positions: "Saldo & Valuasi Rata-Rata Bergerak",
        inspections: "Antrean Inspeksi Mutu",
        accruals: "Akrual GRNI Terbuka",
        movements: "Pergerakan Stok Terbaru",
      },
      stats: {
        stockedItemsWithBalance: "Barang Stok Ber-Saldo",
        carryingValueTotal: "Total Nilai Buku Persediaan",
        openGrniTotal: "Total Akrual GRNI Terbuka",
        restrictedItemCount: "Item Berstatus Dibatasi (QI / Blokir)",
      },
      filterSearchLabel: "Cari SKU, referensi GRNI, atau PO",
      filterSearchPlaceholder: "Cari kode SKU, GRNI, atau PO...",
      filterStatusLabel: "Saring bucket status stok",
      allStockStatuses: "Semua Status Stok",
      refreshButton: "Segarkan",
      positionsCardTitle: "Posisi Stok & Biaya Rata-Rata Bergerak (Perpetual)",
      emptyPositionsTitle: "Belum Ada Saldo Persediaan Bernilai",
      emptyPositionsBody:
        "Rekam dan konfirmasi penerimaan stok bernilai pada modul Penerimaan untuk mengisi posisi stok dan pool valuasi entitas ini.",
      colItem: "Kode & Nama Barang",
      colBuckets: "Bucket Status Stok & Tersedia",
      colValuedQty: "Total Dinilai",
      colMovingAverageCost: "HPP Rata-Rata & Nilai Buku",
      colPoolStatus: "Status Pool",
      colAction: "Buku Besar",
      inspectLedgerButton: "Buka Buku Besar",
      activeLedgerButton: "Buku Besar Dibuka",
      bucketCodes: {
        unrestricted: "Bebas",
        qi: "Inspeksi Mutu",
        blocked: "Diblokir",
        available: "Siap Pakai",
      },
      poolStatusLabels: {
        ACTIVE: "Pool Aktif",
        BLOCKED: "Diblokir aturan valuasi",
      },
      stockStatusLabels: {
        UNRESTRICTED: "Bebas Pakai",
        QUALITY_INSPECTION: "Inspeksi Mutu",
        BLOCKED: "Diblokir",
      },
      accrualStatusLabels: {
        OPEN: "Terbuka (Belum Ditagih)",
        PARTIALLY_CLEARED: "Sebagian Dikliring",
        CLEARED: "Lunas Dikliring",
      },
      movementTypeLabels: {
        PURCHASE_RECEIPT_ACCEPTANCE: "Penerimaan Stok Pembelian",
        LOCATION_TRANSFER: "Pemindahan Lokasi Gudang",
        QUALITY_STATUS_CHANGE: "Perubahan Status Mutu / Pembatasan",
        OPERATIONAL_ISSUE: "Pemakaian / Pengeluaran Stok Operasional",
        PURCHASE_RETURN_OUTBOUND: "Pengeluaran Retur ke Pemasok",
      },
      entryTypeLabels: {
        RECEIPT_ACCEPTANCE: "Penerimaan Bernilai",
        OPERATIONAL_ISSUE: "Pengeluaran Stok Operasional",
        INVOICE_PRICE_ADJUSTMENT: "Penyesuaian Harga Faktur",
      },
      accrualsCardTitle: "Sub-Buku Besar Akrual GRNI (Menunggu Pencocokan Tiga Arah)",
      emptyAccrualsTitle: "Belum Ada Akrual GRNI Terbuka",
      emptyAccrualsBody:
        "Akrual GRNI terbentuk otomatis ketika penerimaan barang diterima bernilai.",
      colAccrualRef: "Nomor GRNI & Tanggal",
      colSourceChain: "Rantai Sumber (Penerimaan / GRN / PO / GL)",
      colSupplier: "Pemasok",
      colOpenVsAccrued: "Sisa Terbuka & Nilai Akrual",
      colAccrualStatus: "Status GRNI",
      movementsCardTitle: "Riwayat Pergerakan Stok",
      emptyMovementsTitle: "Belum Ada Mutasi Stok",
      emptyMovementsBody: "Belum terdapat transaksi mutasi persediaan pada entitas ini.",
      colMovementRef: "Nomor Mutasi & Tanggal",
      colMovementType: "Jenis & Sumber Dokumen",
      colMovementQtyVal: "Kuantitas & Valuasi (IDR)",
      colMovementActor: "Operator Pelaksana",
      ledgerCardTitle: "Buku Besar Valuasi Rata-Rata Bergerak Per Item",
      loadingLedger: "Memuat buku besar valuasi...",
      selectItemPrompt: "Pilih baris barang pada tabel posisi stok di atas untuk menelusuri riwayat HPP dan tautan jurnal GL.",
      emptyLedgerEntries: "Belum terdapat entri buku besar valuasi untuk barang ini.",
      colLedgerSeq: "Urutan",
      colLedgerSource: "Tanggal, Sumber & Jurnal GL",
      colLedgerDelta: "Delta Qty · Biaya Satuan · Nilai",
      colLedgerBeforeAfterCost: "HPP Sebelum → Sesudah",
      colLedgerCarrying: "Qty Akhir & Nilai Buku",
      openReceivingLink: "Buka Penerimaan Gudang",
      zoneTypeLabels: {
        RECEIVING_STAGING: "Area Penerimaan",
        STORAGE: "Rak Penyimpanan",
        QUARANTINE: "Zona Karantina Mutu",
        BLOCKED_HOLD: "Area Barang Diblokir",
        DISPATCH: "Area Pengiriman",
      },
      lotPolicyLabels: {
        NONE: "Tanpa Lot",
        OPTIONAL: "Lot Opsional",
        REQUIRED: "Lot Wajib",
      },
      inspectionStatusLabels: {
        PENDING: "Menunggu Inspeksi",
        PARTIALLY_DECIDED: "Sebagian Diputuskan",
        COMPLETED: "Selesai",
      },
      reservationStatusLabels: {
        ACTIVE: "Aktif",
        PARTIALLY_CONSUMED: "Sebagian Terpakai",
        FULFILLED: "Terpenuhi",
        RELEASED: "Dilepaskan",
      },
      reservationSourceLabels: {
        SALES_ORDER: "Pesanan Penjualan",
        MANUAL_HOLD: "Penahanan Manual",
        FULFILLMENT: "Pemenuhan Gudang",
      },
      qualityReasonLabels: {
        PASSED_SPECIFICATION: "Lulus Uji Spesifikasi",
        DAMAGED_OR_CONTAMINATED: "Kemasan Rusak / Terkontaminasi",
        SPEC_DEVIATION_HOLD: "Tahan Deviasi Spesifikasi",
        MISSING_CERTIFICATE: "Dokumen Sertifikat / COA Kurang",
        SUPERVISOR_REEVALUATION: "Evaluasi Ulang Pengawas",
      },
      inspectionsTab: {
        cardTitle: "Antrean Inspeksi Mutu Penerimaan (Karantina)",
        emptyTitle: "Tidak Ada Antrean Inspeksi Mutu",
        emptyBody: "Penerimaan bernilai dengan status Inspeksi Mutu akan otomatis muncul di sini untuk disposisi rilis atau blokir.",
        colInspectionRef: "Nomor Inspeksi & Sumber",
        colSourceLot: "Barang, Lokasi Karantina & Lot",
        colQuantities: "Ringkasan Kuantitas (Pending / Rilis / Blokir)",
        colStatusAction: "Status & Tindak Lanjut",
        openItemButton: "Buka Rincian Stok & Disposisi",
        releasedPrefix: "Dirilis",
        blockedPrefix: "Diblokir",
        pendingPrefix: "Menunggu",
      },
      detailSheet: {
        sectionTitle: "Rincian Ketersediaan Stok, Lokasi, Lot & Operasi",
        loadingDetail: "Memuat rincian lokasi, lot, inspeksi, dan reservasi...",
        selectPrompt: "Pilih baris barang pada tabel posisi stok di atas untuk mengelola lokasi, lot, disposisi mutu, dan reservasi.",
        reconciledBadge: "Terekonsiliasi",
        unreconciledBadge: "Perlu Pemeriksaan Rekonsiliasi",
        lotPolicyPrefix: "Kebijakan Lot",
        metricTotalValued: "Total Dinilai",
        metricUnrestricted: "Bebas Pakai",
        metricQualityInspection: "Karantina Mutu",
        metricBlocked: "Diblokir",
        metricReserved: "Direservasi",
        metricAvailable: "Tersedia Pemenuhan",
        subTabOperations: "Lokasi, Lot & Operasi",
        subTabTimeline: "Status & Linimasa Mutasi",
        balancesTitle: "Saldo per Lokasi Gudang, Lot & Status",
        emptyBalances: "Belum ada rincian saldo lokasi pada barang ini.",
        colLocationZone: "Gudang & Lokasi (Zona)",
        colLotExpiry: "Nomor Lot & Kedaluwarsa",
        colStockStatus: "Status Stok",
        colOnHandReservedAvailable: "Di Tangan · Direservasi · Tersedia",
        operationsTitle: "Panel Operasi Persediaan & Mutu",
        qualityReadOnlyNotice:
          "Mode baca mutu: Anda dapat mengelola operasional gudang namun tidak memiliki hak inspeksi mutu, sehingga keputusan rilis atau blokir dikunci.",
        warehouseManageReadOnlyNotice:
          "Mode baca saja: Anda tidak memiliki hak mengelola persediaan pada entitas ini untuk memindahkan stok, membuat reservasi, atau menambah lokasi.",
        dispositionCardTitle: "Keputusan Disposisi Inspeksi Mutu",
        inspectionSelectLabel: "Dokumen Inspeksi Antrean",
        releaseQtyLabel: "Qty Rilis ke Bebas Pakai",
        releaseLocationLabel: "Lokasi Rak Rilis",
        blockQtyLabel: "Qty Diblokir",
        blockLocationLabel: "Lokasi Blokir",
        reasonCodeLabel: "Kode Alasan Mutu",
        evidenceRefLabel: "Ref Sertifikat / COA (Opsional)",
        notesLabel: "Catatan Keputusan / Mutasi (Opsional)",
        submitDispositionBusy: "Menyimpan Disposisi...",
        submitDispositionButton: "Catat Disposisi Mutu",
        dispositionSuccessPrefix: "Disposisi mutu tercatat permanen melalui mutasi",
        invalidDispositionQtyError: "Masukkan kuantitas rilis dan/atau blokir bernilai positif (total > 0).",
        invalidPositiveQtyError: "Masukkan kuantitas bernilai positif (> 0).",
        noPendingInspections: "Tidak ada inspeksi karantina yang menunggu keputusan pada item ini.",
        transferCardTitle: "Pemindahan Lokasi Dalam Gudang (Tanpa Mengubah Nilai Buku)",
        sourceBalanceLabel: "Saldo & Lokasi Asal",
        emptyMovableBalancesOption: "Tidak ada saldo lokasi ber-stok",
        targetLocationLabel: "Lokasi Tujuan (Gudang Sama)",
        emptyTransferTargetOption: "Tidak ada lokasi tujuan berzona kompatibel",
        transferQtyLabel: "Kuantitas Pindah",
        postingDateLabel: "Tanggal Mutasi",
        submitTransferBusy: "Memindahkan Stok...",
        submitTransferButton: "Pindahkan Lokasi",
        transferSuccessPrefix: "Stok dipindahkan melalui mutasi",
        statusTransitionCardTitle: "Penahanan / Pembukaan Blokir Status Manual (Mutu)",
        fromStatusLabel: "Dari Status",
        toStatusLabel: "Ke Status",
        fromLocationLabel: "Lokasi Asal",
        toLocationLabel: "Lokasi Tujuan",
        statusQtyLabel: "Kuantitas Ubah Status",
        submitStatusBusy: "Memproses Perubahan Status...",
        submitStatusButton: "Terapkan Perubahan Status",
        statusSuccessPrefix: "Status stok diperbarui melalui mutasi",
        reservationCardTitle: "Buat Reservasi Stok Eksplisit",
        resLocationLabel: "Lokasi Bebas Pakai",
        emptyReserveBalanceOption: "Tidak ada saldo Bebas Pakai tersedia untuk direservasi",
        resLotLabel: "Lot (Bila Ada)",
        resSourceTypeLabel: "Jenis Sumber",
        resSourceDocLabel: "Nomor Dokumen Sumber",
        resQtyLabel: "Kuantitas Direservasi",
        resNotesLabel: "Catatan Reservasi (Opsional)",
        submitReserveBusy: "Membuat Reservasi...",
        submitReserveButton: "Kunci Reservasi Stok",
        reserveSuccessPrefix: "Reservasi dibuat:",
        reservationsTableTitle: "Daftar Reservasi Aktif & Riwayat Pelepasan",
        emptyReservations: "Belum ada reservasi tercatat untuk item ini.",
        releaseQtyPlaceholder: "Kosongkan = semua",
        releaseButton: "Lepas Sebagian / Nilai",
        releaseAllButton: "Lepas Semua",
        releaseBusy: "Melepas...",
        colResRef: "Nomor Reservasi & Tanggal",
        colResSource: "Sumber & Lokasi / Lot",
        colResQty: "Reservasi · Lepas · Sisa",
        colResStatus: "Status & Aksi",
        warehouseToggleLabel: "Kelola Gudang & Lokasi Tambahan",
        warehouseCodeLabel: "Kode Gudang",
        warehouseNameLabel: "Nama Gudang",
        createWarehouseButton: "Tambah Gudang",
        warehouseSelectLabel: "Gudang Induk",
        locationCodeLabel: "Kode Lokasi",
        locationNameLabel: "Nama Lokasi",
        zoneTypeLabel: "Zona Lokasi",
        defaultReceivingLabel: "Lokasi default penerimaan",
        createLocationButton: "Simpan Lokasi Baru",
        createBusy: "Menyimpan...",
        warehouseCreatedMsg: "Gudang baru berhasil dibuat:",
        locationCreatedMsg: "Lokasi gudang baru berhasil dibuat:",
        timelineTitle: "Linimasa Mutasi Status, Lokasi & Valuasi",
        emptyTimeline: "Belum ada riwayat mutasi stok untuk item ini.",
        colTimelineRef: "Nomor Mutasi & Tanggal",
        colTimelineLocationLot: "Lokasi, Zona & Lot",
        colTimelineDelta: "Status & Delta Kuantitas",
        colTimelineCost: "HPP Satuan · Nilai Buku Delta",
        issueCardTitle: "Pengeluaran Stok Operasional (Dr 5100 HPP / Cr 1300 Persediaan)",
        issueHint:
          "Keluarkan stok berstatus Bebas Pakai dan tidak tereservasi pada HPP rata-rata bergerak saat ini.",
        issueSourceLabel: "Referensi Pemakaian",
        issueLocationLabel: "Saldo Lokasi & Lot",
        issueQtyLabel: "Kuantitas Keluar",
        issueNotesLabel: "Catatan Pemakaian",
        issueSubmitButton: "Posting Pengeluaran Stok",
        issueSubmitBusy: "Memposting pengeluaran...",
        issueSuccessPrefix: "Pengeluaran stok tercatat:",
        issueLotSelectLabel: "Lot",
        noLotOption: "Tanpa Lot",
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
        duplicate_warehouse_code: "Kode gudang sudah terdaftar pada entitas hukum ini.",
        duplicate_location_code: "Kode lokasi sudah terdaftar pada entitas hukum ini.",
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
      pageTitle: "Hutang Usaha (AP), Pencocokan 3-Arah & Selisih Harga",
      backToOverview: "Ringkasan Entitas",
      loadErrorTitle: "Gagal memuat modul Hutang Usaha entitas",
      retryButton: "Muat Ulang Data AP",
      accessDeniedTitle: "Akses Modul Hutang Usaha Ditolak",
      accessDeniedBody:
        "Hak akses entitas Anda tidak mencakup pembacaan atau pengelolaan faktur pemasok.",
      readOnlyBanner:
        "Mode baca saja: Anda memiliki izin baca AP tanpa izin ubah, persetujuan selisih harga, atau posting jurnal.",
      od03GovernanceTitle: "Kebijakan Pencocokan Tiga Arah & Jenis Tagihan Aktif",
      od03GovernanceBody:
        "Toleransi otomatis untuk selisih harga, kuantitas, dan saldo adalah nol (pencocokan tepat). Kelebihan tagih kuantitas dan selisih saldo memblokir posting; selisih harga memerlukan persetujuan independen dan diaporsionasi ke sisa cakupan stok (1300 Persediaan) dan selisih harga pembelian (5200).",
      od08GovernanceBody:
        "Hanya tagihan pemasok berbasis PO yang diaktifkan. Pengeluaran Non-PO dan Uang Muka Pemasok ditolak sampai kebijakannya disetujui.",
      od07TaxDisclaimer:
        "Kode pajak PPN Masukan & PPh 23 berstatus dapat dikonfigurasi; pastikan Faktur Pajak & NPWP lawan transaksi terverifikasi sebelum pelaporan.",
      tabListLabel: "Tampilan modul Hutang Usaha",
      tabs: {
        bills: "Faktur Pemasok",
        grniQueue: "Antrean GRNI Terbuka",
        subledger: "Sub-Buku Besar AP & Jurnal",
        policyTax: "Kebijakan Match & Pajak",
      },
      stats: {
        openPayableLiability: "Saldo Hutang Usaha Terbuka",
        openGrniPool: "Akrual GRNI Menunggu Tagihan",
        pendingApprovalBills: "Menunggu Persetujuan 4-Mata",
        blockedPayables: "Hutang Ditahan Pembayaran",
      },
      refreshButton: "Segarkan",
      newBillButton: "Buat Faktur Pemasok Baru",
      filterSearchLabel: "Cari nomor faktur, PO, atau pemasok",
      filterSearchPlaceholder: "Cari BILL / INV / PO / Pemasok...",
      billsCardTitle: "Daftar Faktur Pemasok & Status Pencocokan 3-Arah",
      emptyBillsTitle: "Belum Ada Faktur Pemasok",
      emptyBillsBody:
        "Buat draf faktur pemasok dari tab Antrean GRNI Terbuka untuk mencocokkan PO, penerimaan bernilai, dan faktur vendor.",
      grniQueueCardTitle: "Baris Akrual GRNI Terbuka Siap Ditagih (PO Three-Way Match)",
      emptyGrniTitle: "Semua GRNI Telah Ditagih",
      emptyGrniBody:
        "Belum terdapat baris akrual GRNI dengan sisa kuantitas terbuka untuk entitas hukum ini.",
      subledgerCardTitle: "Sub-Buku Besar Hutang Usaha & Revaluasi Harga",
      emptyPayablesTitle: "Belum Ada Saldo AP Terbuka",
      emptyPayablesBody: "Item Hutang Usaha muncul otomatis ketika faktur pemasok yang telah disetujui diposting.",
      priceAdjustmentsTitle: "Riwayat Penyesuaian Valuasi & Selisih Harga",
      emptyPriceAdjustments: "Belum ada pencatatan selisih harga faktur pada entitas ini.",
      policySectionTitle: "Kebijakan Pencocokan Tiga Arah Aktif",
      exactMatchPolicyLabel: "Pencocokan tiga arah tanpa toleransi",
      taxTableTitle: "Kode Pajak Aktif untuk Tagihan Pemasok",
      createBillAction: "Tagih Baris Ini",
      composer: {
        titleNew: "Buat & Pratinjau Faktur Pemasok (Match 3-Arah)",
        titleEditPrefix: "Ubah Draf Faktur",
        cancelButton: "Tutup Formulir",
        poSelectLabel: "Pesanan Pembelian (PO) & Pemasok",
        emptyPoOption: "Pilih PO dengan GRNI terbuka...",
        accrualLineSelectLabel: "Baris Akrual Penerimaan (GRNI)",
        emptyAccrualOption: "Pilih baris GRNI...",
        billTypeLabel: "Jenis Tagihan",
        vendorInvoiceLabel: "Nomor Faktur Vendor",
        taxInvoiceLabel: "Nomor Seri Faktur Pajak (Opsional)",
        withholdingSlipLabel: "Ref. Bukti Potong PPh (Opsional)",
        invoiceDateLabel: "Tanggal Faktur",
        dueDateLabel: "Tanggal Jatuh Tempo",
        postingDateLabel: "Tanggal Pratinjau Posting GL",
        declaredGrossLabel: "Total Bruto Faktur Vendor (IDR)",
        syncComputedGrossButton: "Samakan dengan Hitungan",
        billedQtyLabel: "Qty Ditagih (Base)",
        invoiceUnitPriceLabel: "Harga Satuan Faktur (IDR)",
        ppnCodeLabel: "Pajak Masukan (PPN)",
        pphCodeLabel: "Pemotongan (PPh 23)",
        noneOption: "Tanpa Pemotongan PPh",
        selectOptionPlaceholder: "Pilih kode pajak...",
        notesLabel: "Catatan Faktur",
        previewButton: "Pratinjau Match 3-Arah & Dampak GL",
        previewBusy: "Menghitung...",
        saveDraftButton: "Simpan Draf Faktur",
        updateDraftButton: "Simpan Perubahan Draf",
        saveBusy: "Menyimpan...",
        previewTitle: "Hasil Pratinjau Pencocokan Tiga Arah & Aporsionasi Cakupan Stok",
        comparisonTitle: "Perbandingan Baris: PO · GRNI Terbuka · Faktur",
        colOrderedAcceptedOpen: "PO · Sisa GRNI · Stok Pool",
        colBilledPrice: "Qty & Harga Faktur",
        colVarianceSplit: "Selisih & Split 1300/5200",
        colTaxes: "Pajak PPN / PPh",
        journalPreviewTitle: "Pratinjau Jurnal GL",
        colJournalSide: "Posisi",
        colJournalAccount: "Akun GL",
        colJournalAmount: "Nominal (IDR)",
        sideDebit: "Debit",
        sideCredit: "Kredit",
        coveredStockLabel: "Porsi Stok Ada (Ke Persediaan 1300)",
        uncoveredPpvLabel: "Porsi Sudah Terpakai (Ke PPV 5200)",
        projectedCostLabel: "Proyeksi HPP Baru",
        bdDiffLabel: "Selisih Bruto (BD)",
        netApLabel: "Net AP Dibayar (2100)",
        stalePreviewNotice: "Nilai masukan berubah. Klik Pratinjau ulang sebelum menyimpan atau memposting.",
      },
      detail: {
        sectionTitle: "Detail Faktur Pemasok, Jejak Audit & Kontrol AP",
        closeButton: "Tutup Detail",
        headerRef: "Nomor & Jenis",
        headerVendor: "Pemasok & Jadwal",
        headerDates: "Faktur / Jatuh Tempo",
        headerMatchStatus: "Status Match 3-Arah",
        headerPaymentBlock: "Status Blokir Pembayaran",
        headerTotals: "Ringkasan Nilai (IDR)",
        colAction: "Aksi",
        openDetailButton: "Buka Detail",
        activeDetailButton: "Detail Terbuka",
        colLineVarianceOutcome: "Selisih & Outcome Match",
        editDraftButton: "Ubah Draf Faktur",
        blockingReasonsTitle: "Alasan Pemblokiran Pencocokan 3-Arah",
        linesTitle: "Rincian Baris Faktur & Outcome Match",
        adjustmentsTitle: "Catatan Aporsionasi Cakupan Stok & Revaluasi",
        taxesTitle: "Determinasi Pajak Faktur",
        evaluationsTitle: "Riwayat Evaluasi Pencocokan (Audit)",
        submitButton: "Ajukan Persetujuan 4-Mata",
        submitBusy: "Mengajukan...",
        approveButton: "Setujui Faktur",
        rejectButton: "Tolak ke Draf",
        decideBusy: "Memproses keputusan...",
        approveVarianceCheckbox: "Konfirmasi persetujuan selisih harga satuan (PP) terhadap biaya penerimaan GRNI",
        applyBlockCheckbox: "Tahan pembayaran saat diposting (PAYMENT_BLOCKED)",
        decisionReasonLabel: "Alasan Keputusan Persetujuan",
        decisionReasonPlaceholder: "Mis. Selisih harga disetujui sesuai adendum supplier",
        blockReasonLabel: "Alasan Penahanan Pembayaran",
        sodSelfApprovalNotice:
          "Pemisahan tugas: pengaju faktur tidak boleh menyetujui atau menolak faktur yang diajukannya sendiri.",
        postSectionTitle: "Posting ke AP, Persediaan & Buku Besar (GL)",
        postingDateLabel: "Tanggal Posting GL",
        postButton: "Tinjau Posting Faktur",
        postConfirmButton: "Posting Permanen",
        postCancelButton: "Batal",
        postWarning: "Posting mencatat faktur di utang usaha dan buku besar serta dapat menyesuaikan nilai persediaan. Setelah diposting, faktur tidak dapat diedit.",
        postBusy: "Memposting...",
        blockControlTitle: "Kontrol Blokir / Rilis Pembayaran Hutang Usaha",
        holdPaymentButton: "Tahan Pembayaran",
        releasePaymentButton: "Rilis Blokir Pembayaran",
        blockBusy: "Memperbarui...",
        blockActionReasonLabel: "Alasan Blokir / Rilis",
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
        unbilledGrniShort: "Sisa GRNI",
        poolOnHandShort: "Stok Pool",
        onHandBeforeBillShort: "Stok sebelum tagihan",
        coveredShort: "Tertutup",
        uncoveredShort: "Tak tertutup",
        inv1300Short: "1300 Persediaan",
        ppv5200Short: "5200 PPV",
        openShort: "Terbuka",
        dueShort: "Jt Tempo",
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
        DRAFT_PREVIEW: "Pratinjau Draf",
        SUBMIT: "Pengajuan",
        POST_COMMIT: "Posting GL",
      },
      billStatusLabels: {
        DRAFT: "Draf",
        PENDING_APPROVAL: "Menunggu Persetujuan",
        APPROVED: "Disetujui (Siap Post)",
        POSTED: "Sudah Diposting",
        CANCELLED: "Dibatalkan",
      },
      matchStatusLabels: {
        MATCHED: "Cocok Tepat (Exact Match)",
        WITHIN_TOLERANCE: "Dalam Toleransi",
        APPROVAL_REQUIRED: "Wajib Persetujuan Selisih",
        POSTING_BLOCKED: "Diblokir Sebelum Post",
      },
      dimensionOutcomeLabels: {
        MATCHED: "Cocok",
        WITHIN_TOLERANCE: "Dalam Toleransi",
        VARIANCE_APPROVAL_REQUIRED: "Perlu Persetujuan",
        BLOCKED: "Diblokir",
      },
      paymentBlockLabels: {
        NONE: "Siap Dibayar",
        PAYMENT_BLOCKED: "Pembayaran Ditahan",
        RELEASED: "Blokir Dirilis",
      },
      payableStatusLabels: {
        OPEN: "Terbuka",
        PARTIALLY_PAID: "Dibayar Sebagian",
        PAID: "Lunas",
        REVERSED: "Dibalik",
      },
      taxRoleLabels: {
        PPN_INPUT: "PPN Masukan",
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
          "Kuantitas ditagih melebihi sisa kapasitas GRNI yang belum ditagih (DQ = 0).",
        posting_blocked:
          "Faktur ditandai Diblokir (POSTING_BLOCKED) dan tidak dapat diposting.",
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
      pageTitle: "Retur Pemasok, Penggantian & Kredit",
      lead: "Penanganan penolakan fisik di dermaga, retur bernilai sebelum tagihan, dan retur setelah faktur AP diposting dengan kontrol persetujuan independen serta kebijakan retur dan pajak.",
      backToOverview: "Kembali ke Ringkasan",
      loadErrorTitle: "Gagal Memuat Modul Retur Pemasok",
      retryButton: "Coba Lagi",
      refreshButton: "Segarkan",
      readOnlyBanner:
        "Mode baca saja: peran Anda pada entitas ini hanya dapat melihat data; penyusunan draf, persetujuan, eksekusi retur, dan penerimaan pengganti dinonaktifkan.",
      od05PolicyBanner:
        "Penolakan di dermaga dan penerimaan belum ditagih mendukung penggantian (RPA) tanpa faktur tambahan; retur setelah faktur AP diposting wajib menggunakan Nota Kredit Pemasok dan diblokir untuk penggantian langsung atau faktur yang sudah dibayar.",
      od07PolicyBanner:
        "Retur faktur kena PPN wajib mencantumkan Nomor Nota Retur sebelum pengiriman atau eksekusi. Pembalikan PPN mengkredit 1410 PPN Masukan; faktur dengan pemotongan PPh diblokir sementara.",
      matrixToggleShow: "Lihat aturan retur",
      matrixToggleHide: "Sembunyikan aturan retur",
      matrixTitle: "Aturan retur pemasok",
      colMatrixCase: "Kasus Retur",
      colMatrixResolution: "Resolusi",
      colMatrixPrecondition: "Prasyarat",
      colMatrixEffect: "Dampak Stok, GRNI & GL",
      colMatrixDisposition: "Keputusan",
      stats: {
        pendingApprovalCount: "Menunggu Persetujuan",
        openReplacementCount: "Otorisasi Pengganti Terbuka (RPA)",
        unbilledGrniReversedTotal: "Akumulasi Balik GRNI Belum Ditagih",
        supplierCreditNotesTotal: "Akumulasi Nota Kredit Pemasok",
      },
      tabListLabel: "Tampilan buku besar retur pemasok",
      tabs: {
        queued: "Antrean Sumber Retur",
        returns: "Otorisasi Retur (SRN)",
        replacements: "Penggantian Barang (RPA)",
        credits: "Nota Kredit Pemasok (SCN)",
      },
      subQueues: {
        m1Unvalued: "Penolakan di Dermaga Tanpa Nilai",
        m2Unbilled: "Penerimaan Bernilai Belum Ditagih",
        m3Billed: "Faktur AP Terposting",
      },
      prepareReturnButton: "Buat Retur",
      receiveReplacementButton: "Terima Pengganti",
      openDetailButton: "Buka Detail",
      activeDetailButton: "Sedang Dibuka",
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
        grniShort: "GRNI",
        poolShort: "Saldo",
        grniOpenShort: "Sisa GRNI",
        dockCustodyLabel: "Kustodi Dermaga",
      },
      matrixRulesByCode: {
        M1: {
          label: "Ditolak di dermaga",
          resolution: "Penggantian Barang (RPA) / Tutup Tanpa Pengganti",
          precondition: "Kuantitas ditolak pada pemeriksaan dermaga (belum diterima bernilai)",
          effect: "Nol jurnal GL/Persediaan/GRNI; opsional otorisasi pengganti RPA (tagihan tambahan Rp 0)",
        },
        M2: {
          label: "Retur stok belum ditagih",
          resolution: "Tutup Tanpa Pengganti / Penggantian Barang (RPA)",
          precondition: "GRNI belum ditagih, stok bebas/diblokir tersedia, periode terbuka, disetujui empat mata",
          effect: "Pengeluaran stok (MAC) Kredit 1300, Debit 2110 GRNI +/- 5200 PPV, dan opsional RPA",
        },
        M3: {
          label: "Nota kredit pemasok",
          resolution: "Nota Kredit Pemasok (SCN)",
          precondition: "Faktur terposting belum dibayar, PPh nol, wajib Nota Retur jika kena PPN, disetujui empat mata AP",
          effect: "Kredit 1300 Persediaan + Nota Kredit SCN + Debit 2100 AP + Kredit 1410 PPN +/- 5200 PPV",
        },
        M4: {
          label: "Penggantian setelah penagihan",
          resolution: "Penggantian Barang (RPA)",
          precondition: "Barang berasal dari faktur AP yang sudah diposting",
          effect: "Diblokir otomatis oleh kebijakan retur; wajib menggunakan Nota Kredit Pemasok",
        },
        M5: {
          label: "Tagihan lunas atau dibayar sebagian",
          resolution: "Nota Kredit Pemasok (SCN)",
          precondition: "Faktur AP terkait sudah dibayar sebagian atau penuh",
          effect: "Diblokir otomatis oleh kebijakan retur karena tagihan sudah dibayar; memerlukan mekanisme pengembalian kas terpisah",
        },
        M6: {
          label: "Tagihan dengan pemotongan PPh",
          resolution: "Nota Kredit Pemasok (SCN)",
          precondition: "Baris faktur AP mengandung pemotongan pajak PPh",
          effect: "Diblokir otomatis oleh aturan pajak hingga prosedur penyesuaian pemotongan PPh ditetapkan",
        },
        M7: {
          label: "Periode ditutup atau dikunci",
          resolution: "Semua Mode (Retur Bernilai)",
          precondition: "Periode akuntansi pada tanggal posting berstatus Ditutup atau Terkunci",
          effect: "Posting hanya dapat dilakukan pada periode terbuka. Pilih tanggal posting dalam periode terbuka.",
        },
      },
      paidAmountShort: "Dibayar",
      emptyUnvaluedTitle: "Tidak Ada Penolakan Dermaga Terbuka",
      emptyUnvaluedBody: "Unit yang ditolak di dermaga (belum diklaim retur) akan muncul di sini.",
      emptyUnbilledTitle: "Tidak Ada Baris GRNI Belum Ditagih",
      emptyUnbilledBody: "Penerimaan bernilai dengan saldo belum ditagih dan stok tersedia muncul di sini.",
      emptyBilledTitle: "Tidak Ada Baris Faktur Terposting",
      emptyBilledBody: "Baris faktur AP berstatus terposting yang memenuhi syarat Nota Kredit akan muncul di sini.",
      emptyReturnsTitle: "Belum Ada Dokumen Retur Pemasok",
      emptyReturnsBody: "Pilih sumber dari Antrean Sumber Retur untuk menyusun retur pemasok.",
      emptyReplacementsTitle: "Belum Ada Otorisasi Penggantian (RPA)",
      emptyReplacementsBody: "RPA diterbitkan otomatis saat retur dengan mode penggantian dieksekusi.",
      emptyCreditsTitle: "Belum Ada Nota Kredit Pemasok (SCN)",
      emptyCreditsBody: "Nota Kredit SCN-YYYY-NNNNN tercatat otomatis saat retur dengan Nota Kredit dieksekusi.",
      colSourceDoc: "Dokumen Sumber",
      colItemAndPo: "Barang & PO",
      colQtyEligible: "Kuantitas & Sisa Layak",
      colUnitCostPrice: "Biaya / Harga Satuan",
      colMatrixState: "Kelayakan retur",
      colAction: "Tindakan",
      colReturnNumber: "Nomor Retur & Tanggal",
      colCaseAndMode: "Kasus & Mode Resolusi",
      colAmounts: "Dampak Nilai (Inv / GRNI / Kredit)",
      colStatus: "Status & Pelaku",
      colRpaNumber: "Nomor RPA & Retur",
      colRpaEntitlement: "Jatah Kuantitas Pengganti",
      colRpaCost: "Biaya satuan pengganti yang disetujui",
      colCreditNumber: "Nomor SCN & Faktur",
      colNotaRetur: "Nota Retur Pajak",
      colCreditBreakdown: "Rincian Kredit (DPP / PPN / Total / PPV)",
      colPostedRefs: "Jurnal & Mutasi Stok",
      composer: {
        title: "Penyusun Retur Pemasok & Pratinjau Dampak Langsung",
        closeButton: "Tutup Penyusun",
        sourceSummaryLabel: "Sumber Terpilih",
        caseTypeLabel: "Jenis Kasus Retur",
        resolutionModeLabel: "Mode Resolusi",
        returnDateLabel: "Tanggal Retur",
        reasonCodeLabel: "Alasan Retur",
        carrierRefLabel: "Referensi Ekspedisi / Resi",
        carrierRefPlaceholder: "Mis. TRK-JKT-001",
        taxReturnNoteLabel: "Nomor Nota Retur Pajak",
        taxReturnNotePlaceholder: "Mis. NR-2026-0001",
        taxReturnNoteHint: "Wajib diisi untuk retur faktur kena PPN.",
        notesLabel: "Catatan Retur",
        notesPlaceholder: "Catatan inspeksi atau instruksi pengiriman",
        lineQtyLabel: "Kuantitas Retur (Satuan Dasar)",
        stockLocationLabel: "Lokasi & Status Stok Sumber",
        noLocationNeeded: "Penolakan fisik dermaga — tidak mengurangi saldo stok buku.",
        lineNotesLabel: "Catatan Baris",
        previewButton: "Pratinjau Dampak GL & Kebijakan",
        previewBusy: "Menghitung Pratinjau...",
        saveDraftButton: "Simpan Draf Retur",
        saveDraftBusy: "Menyimpan Draf...",
        updateDraftButton: "Perbarui Draf",
        previewTitle: "Hasil Evaluasi Matriks & Pratinjau Jurnal",
        previewBlockedLabel: "Diblokir Kebijakan",
        previewSupportedLabel: "Memenuhi Syarat",
        previewBlockedGlNotice:
          "Pratinjau entri jurnal ditekan karena skenario ini diblokir oleh kebijakan retur atau aturan pajak.",
        previewZeroGlNotice:
          "Tidak ada entri jurnal untuk ditampilkan pada kombinasi ini.",
        previewPeriodOpen: "Periode Akuntansi Terbuka",
        previewPeriodClosed: "Periode Akuntansi Ditutup",
        previewInventoryCredit: "Kredit Persediaan (1300)",
        previewGrniReversal: "Pembalikan GRNI (2110)",
        previewCreditSubtotal: "Subtotal Kredit (DPP)",
        previewPpnReversal: "Balik PPN Masukan (1410)",
        previewCreditTotal: "Total Nota Kredit (Dr 2100)",
        previewPpvDifference: "Selisih Biaya MAC / PPV (5200)",
        journalPreviewTitle: "Pratinjau Entri Jurnal Seimbang",
        colDebit: "Debit",
        colCredit: "Kredit",
      },
      replacementModal: {
        title: "Terima Pengiriman Pengganti Terkait RPA",
        subtitle: "Catat kedatangan barang pengganti sesuai sisa kuota RPA. Saat stok diterima, gunakan biaya satuan yang telah disetujui.",
        remainingEntitlementLabel: "Sisa Hak Pengganti Terbuka",
        commercialPriceNote: "Harga Komersial Tambahan: Rp 0 (Pengganti tanpa tagihan baru)",
        authorizedCostLabel: "Biaya satuan pengganti yang disetujui",
        receivedQtyLabel: "Kuantitas Diterima (Satuan Dasar)",
        receivedDateLabel: "Tanggal Kedatangan",
        deliveryNoteLabel: "Nomor Surat Jalan Pengganti",
        deliveryNotePlaceholder: "Mis. SJ-RPA-2026-01",
        stationLabel: "Stasiun Penerimaan Dermaga",
        stationPlaceholder: "Dermaga A — Pengganti",
        vehicleRefLabel: "Kendaraan / Segel (Opsional)",
        notesLabel: "Catatan Kedatangan (Opsional)",
        flagInspectionLabel: "Tandai untuk pemeriksaan mutu tambahan di dermaga",
        submitButton: "Catat Kedatangan Pengganti ke GRN",
        submitBusy: "Mencatat Kedatangan...",
        cancelButton: "Batal",
      },
      detail: {
        selectPromptTitle: "Pilih Otorisasi Retur Pemasok",
        selectPromptBody:
          "Pilih baris SRN pada tab Otorisasi Retur atau simpan draf baru untuk melihat rantai asal, persetujuan independen, dan eksekusi buku besar.",
        closeSheet: "Tutup Panel",
        headerReturnNumber: "Nomor Retur & Draf",
        headerSourceChain: "Rantai Dokumen Asal",
        headerSupplier: "Pemasok & Nota Retur",
        headerCaseResolution: "Kasus & Mode Resolusi",
        lineageTitle: "Jejak Referensi Terkait",
        linesTitle: "Rincian Baris Retur & Alokasi Sumber Stok",
        colItem: "Barang",
        colQty: "Kuantitas Retur",
        colInvGrni: "Kredit Persediaan / GRNI",
        colCreditPpnPpv: "Kredit AP / PPN / PPV",
        colSourceBucket: "Lokasi & Status Sumber",
        taxDeterminationsTitle: "Penentuan Pembalikan Pajak Indonesia",
        taxBaseLabel: "Dasar Pembalikan",
        taxAmountLabel: "Pembalikan PPN (1410)",
        creditNoteSummaryTitle: "Nota Kredit Pemasok Tercatat",
        replacementLinksTitle: "Otorisasi Penggantian Barang Terbit (RPA)",
        livePreviewTitle: "Pratinjau Dampak Saat Eksekusi",
        submitButton: "Ajukan Persetujuan",
        submitBusy: "Mengajukan...",
        decisionTitle: "Keputusan Persetujuan Independen",
        decisionReasonLabel: "Catatan / Alasan Keputusan",
        approveButton: "Setujui Retur",
        rejectButton: "Tolak / Kembalikan ke Draf",
        decisionBusy: "Memproses Keputusan...",
        sodHint: "Pemisahan tugas: pengaju retur tidak dapat menyetujui pengajuannya sendiri.",
        executeTitle: "Eksekusi Retur ke Stok, GRNI, Nota Kredit & GL",
        postingDateLabel: "Tanggal Eksekusi / Posting GL",
        executeButton: "Eksekusi Retur Sekarang",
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
        CLOSE_WITHOUT_REPLACEMENT: "Tutup Tanpa Pengganti",
        REPLACEMENT_ONLY: "Penggantian Barang (RPA)",
        AP_CREDIT_NOTE: "Nota Kredit Pemasok (SCN)",
      },
      statusLabels: {
        DRAFT: "Draf",
        PENDING_APPROVAL: "Menunggu Persetujuan",
        APPROVED: "Disetujui (Siap Eksekusi)",
        EXECUTED: "Dieksekusi",
        CANCELLED: "Dibatalkan",
      },
      dispositionLabels: {
        SUPPORTED: "Didukung",
        BLOCKED_POLICY_OD05: "Diblokir kebijakan retur",
        BLOCKED_POLICY_OD07: "Diblokir aturan pajak",
        BLOCKED_CLOSED_PERIOD: "Periode Ditutup",
      },
      rpaStatusLabels: {
        ACTIVE: "Terbuka (Menunggu Pengganti)",
        PARTIALLY_RECEIVED: "Sebagian Diterima",
        FULFILLED: "Terpenuhi Penuh",
        CANCELLED: "Dibatalkan",
      },
      reasonCodeLabels: {
        DAMAGED_OR_DEFECTIVE: "Barang Rusak atau Cacat Mutu",
        WRONG_ITEM_OR_SPEC: "Salah Barang / Tidak Sesuai Spesifikasi",
        OVERDELIVERY_RETURN: "Pengembalian Kelebihan Pengiriman",
        EXPIRED_OR_SHORT_SHELF_LIFE: "Kedaluwarsa atau Umur Simpan Pendek",
        COMMERCIAL_AGREEMENT_RETURN: "Retur Sesuai Kesepakatan Komersial",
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
      pageTitle: "Pembayaran Pemasok, Kliring Keluar & Rekonsiliasi Bank",
      lead: "Penyelesaian AP dua tahap: usulan & simulasi berkas instruksi (0 dampak GL/AP), rilis empat mata ke Kliring Keluar 1120 (Dr 2100 / Cr 1120), dan rekonsiliasi mutasi bank ke Kas 1110.",
      backToOverview: "Kembali ke Ringkasan",
      openPayablesLink: "Buka Buku Besar AP",
      loadErrorTitle: "Gagal memuat data pembayaran dan perbankan",
      retryButton: "Muat Ulang Data",
      refreshButton: "Segarkan",
      readOnlyBanner: "Mode hanya-baca: akun Anda memiliki otoritas melihat pembayaran/bank, namun mutasi usulan, rilis, impor mutasi, dan rekonsiliasi memerlukan izin AP/Keuangan aktif.",
      od06PolicyBanner: "Berkas instruksi pembayaran bersifat simulasi: tidak mengirim dana ke bank dan tidak memposting buku besar atau hutang usaha. Pelepasan ke Kliring Keluar membutuhkan otorisasi independen dan referensi rilis eksplisit.",
      policyToggleShow: "Lihat Tahapan Kliring",
      policyToggleHide: "Sembunyikan Tahapan",
      policyStagesTitle: "Kontrol Penyelesaian Dua Tahap & Kliring Keluar (1120)",
      statsAriaLabel: "Ringkasan metrik penyelesaian dan kliring bank",
      preparedByPrefix: "Disiapkan:",
      releasedByPrefix: "Dirilis:",
      clearingOpenShort: "Kliring 1120:",
      settledShort: "Terekonsiliasi:",
      paidShort: "Dibayar:",
      openShort: "Belum Padan:",
      glCashPrefix: "Kas GL:",
      glClearingPrefix: "Kliring:",
      statusActiveLabel: "Aktif",
      statusInactiveLabel: "Nonaktif",
      stageCards: {
        stage1Title: "1. Draf & Simulasi Berkas",
        stage1Body: "Alokasi faktur AP terbuka; pratinjau CSV hanya simulasi (0 GL, AP tetap terbuka).",
        stage2Title: "2. Rilis dengan Persetujuan Independen",
        stage2Body: "Penyetuju independen + referensi rilis memposting Dr 2100 Hutang / Cr 1120 Kliring Keluar.",
        stage3Title: "3. Rekonsiliasi Mutasi Bank",
        stage3Body: "Padankan baris debit rekening koran (Dr 1120 Kliring / Cr 1110 Kas & Bank) satu kali.",
        stage4Title: "4. Penolakan & Pembalikan",
        stage4Body: "Pembayaran dirilis yang ditolak bank dibalik via jurnal kompensasi, membuka kembali AP.",
      },
      stats: {
        openPayablesTotal: "Saldo Hutang Terbuka Layak",
        pendingReleaseTotal: "Usulan Simulasi / Siap Rilis (0 GL)",
        outboundClearingOpen: "Saldo Kliring Keluar 1120 Terbuka",
        reconciledBankTotal: "Mutasi Kas 1110 Terekonsiliasi",
      },
      proofReconciled: "Kliring 1120 Cocok (GL = Subledger)",
      proofMismatch: "Selisih Kliring 1120 Terdeteksi",
      tabListLabel: "Tampilan penyelesaian pemasok dan bank",
      tabs: {
        payments: "Usulan & Kliring Pembayaran (PAY)",
        reconciliation: "Mutasi Bank & Rekonsiliasi (BST / BMK)",
        accounts: "Rekening Bank & Bukti Kliring 1120",
      },
      composer: {
        toggleOpen: "Buat Usulan Pembayaran",
        toggleClose: "Tutup Form Usulan",
        title: "Komposer Usulan Pembayaran Pemasok (0 GL Saat Draf)",
        bankAccountLabel: "Rekening Sumber Pembayaran",
        payableLabel: "Faktur Hutang Terbuka (AP)",
        allocatedAmountLabel: "Nominal Dialokasikan (IDR)",
        beneficiaryBankLabel: "Bank Tujuan Pemasok",
        beneficiaryAccountLabel: "No. Rekening Pemasok",
        beneficiaryHolderLabel: "Nama Pemilik Rekening",
        paymentMethodLabel: "Metode Pembayaran",
        paymentDateLabel: "Tanggal Pembayaran",
        notesLabel: "Catatan / Keterangan",
        previewTitle: "Konfirmasi Ringkasan Sebelum Rilis",
        previewSimulationWarning: "Menyimpan draf hanya mengunci alokasi antrean — saldo AP dan GL baru berubah setelah rilis empat mata.",
        submitCreate: "Simpan Usulan Pembayaran",
        creating: "Menyimpan usulan...",
        noOpenPayables: "Tidak ada hutang terbuka yang bebas blokir pembayaran.",
        noActiveBankAccounts: "Belum ada rekening bank aktif terkonfigurasi.",
      },
      tables: {
        paymentsTitle: "Daftar Pembayaran & Kliring Pemasok",
        emptyPayments: "Belum ada usulan atau pembayaran pemasok tercatat.",
        colPaymentRef: "Referensi & Berkas Simulasi",
        colSupplierBank: "Pemasok & Rekening Tujuan",
        colStageAmount: "Nominal & Sisa Kliring 1120",
        colClearingJournal: "Status & Jurnal GL",
        colActions: "Tindakan",
        openDetailCta: "Detail & Kontrol",
        openPayablesTitle: "Hutang Usaha (AP) Terbuka Layak Bayar",
        emptyOpenPayables: "Tidak ada saldo AP terbuka.",
        colPayable: "Nomor AP & Pemasok",
        colInvoiceDue: "Faktur & Jatuh Tempo",
        colBalance: "Sisa Terbuka / Sudah Dibayar",
        statementsTitle: "Rekening Koran Bank Terimpor",
        emptyStatements: "Belum ada rekening koran bank diimpor.",
        colStatement: "Nomor & Referensi Mutasi",
        colBankTotals: "Rekening · Total Debit",
        statementLinesTitle: "Baris Mutasi Bank (Staging Rekonsiliasi)",
        emptyStatementLines: "Belum ada baris mutasi bank.",
        colLineRef: "Referensi & Keterangan",
        colDirectionAmt: "Arah & Sisa Belum Padan",
        colMatchStatus: "Status Padan",
        colReconcileAction: "Padankan",
        matchesTitle: "Riwayat Rekonsiliasi Bank (BMK)",
        emptyMatches: "Belum ada padanan rekonsiliasi bank.",
        colMatchNo: "Nomor Padan & Tanggal",
        colMatchedDocs: "Pembayaran & Ref Mutasi",
        colMatchGl: "Jurnal Kliring & Nilai",
        colReverseAction: "Pembalikan",
        bankAccountsTitle: "Master Rekening Bank Entitas",
        emptyBankAccounts: "Belum ada rekening bank.",
      },
      statementImport: {
        toggleOpen: "Impor Mutasi CSV",
        toggleClose: "Tutup Form Impor",
        title: "Impor Baris Rekening Koran CSV (Cegah Duplikasi Sidik Jari)",
        bankAccountLabel: "Rekening Bank Target",
        statementRefLabel: "Referensi Rekening Koran",
        statementDateLabel: "Tanggal Mutasi",
        openingBalLabel: "Saldo Awal (IDR)",
        closingBalLabel: "Saldo Akhir (IDR)",
        csvLabel: "Isi CSV (ValueDate,Direction,Amount,BankReference,Counterparty,Description)",
        csvHelper: "Sidik jari per baris dicegah terimpor dua kali sehingga baris tidak pernah melunasi kliring lebih dari sekali.",
        importCta: "Impor Rekening Koran",
        importing: "Mengimpor...",
      },
      reconcilePanel: {
        matchAction: "Rekonsiliasi Baris",
        targetPaymentLabel: "Pembayaran di Kliring 1120",
        postingDateLabel: "Tanggal Posting GL (1120 -> 1110)",
        matchAmountLabel: "Nominal Padanan (IDR)",
        confirmMatch: "Konfirmasi & Posting Dr 1120 / Cr 1110",
        matching: "Memposting rekonsiliasi...",
        cancelMatch: "Batal",
        noEligiblePayments: "Tidak ada pembayaran berstatus Dirilis / Sebagian Terekonsiliasi pada rekening ini.",
        reverseCta: "Balikkan Padanan",
        reversing: "Membalikkan...",
        reverseReasonLabel: "Alasan Pembalikan",
        defaultReverseReason: "Koreksi pencocokan rekening koran bank",
      },
      bankConfig: {
        title: "Konfigurasi Rekening Bank Operasional",
        accountCodeLabel: "Kode Rekening",
        bankNameLabel: "Nama Bank",
        branchNameLabel: "Cabang",
        accountNumberLabel: "Nomor Rekening",
        holderNameLabel: "Atas Nama",
        glCashLabel: "Akun GL Kas & Bank (1110)",
        glClearingLabel: "Akun GL Kliring Keluar (1120)",
        saveCta: "Simpan Rekening Bank",
        saving: "Menyimpan...",
        clearingProofTitle: "Pembuktian Saldo Kliring Keluar 1120 (GL vs Subledger)",
        glClearingBalance: "Saldo Kredit Neto Akun 1120 di GL",
        subledgerClearingBalance: "Total Sisa Kliring Pembayaran Dirilis",
        discrepancyLabel: "Selisih GL vs Subledger",
        glCashBalance: "Saldo Neto Kas & Bank 1110",
      },
      detail: {
        sheetLabel: "Rincian Penyelesaian Pembayaran",
        closeLabel: "Tutup panel rincian pembayaran",
        headerPayment: "Pembayaran & Pembuat",
        headerBankBeneficiary: "Rekening Sumber & Penerima",
        headerAmounts: "Total & Saldo Kliring",
        stageBannerSimulated: "Tahap 1/2: Berkas simulasi tidak memengaruhi GL atau saldo AP sampai dirilis independen.",
        stageBannerReleased: "Tahap 3 (Kliring Terbuka): Dr 2100 / Cr 1120 sudah diposting; menunggu padanan mutasi bank.",
        stageBannerReconciled: "Tahap 4 (Selesai): Kliring Keluar 1120 telah ditutup bersih ke Kas 1110.",
        stageBannerRejected: "Dibatalkan Bank: Jurnal kompensasi Dr 1120 / Cr 2100 membuka kembali faktur AP.",
        allocationsTitle: "Alokasi Faktur Hutang Pemasok",
        colPayableNo: "Nomor AP",
        colInvoiceNo: "Faktur Pemasok",
        colBefore: "Terbuka Sebelum",
        colAllocated: "Dialokasikan",
        colAfter: "Sisa Setelah",
        instructionsTitle: "Berkas Instruksi Simulasi (Non-Live · 0 GL)",
        noInstructions: "Belum ada berkas simulasi dibuat.",
        simulateFileBtn: "Hasilkan Berkas Simulasi (0 GL)",
        simulatingFile: "Membuat simulasi...",
        simulationWarningBadge: "SIMULASI · BUKAN TRANSFER LANGSUNG",
        submitBtn: "Ajukan Rilis Empat Mata",
        submitting: "Mengajukan...",
        releaseTitle: "Otorisasi Rilis Pembayaran Independen",
        releaseRefLabel: "Referensi Rilis Bank / Batch Token",
        postingDateLabel: "Tanggal Posting GL Rilis",
        releaseBtn: "Rilis & Posting Dr 2100 / Cr 1120",
        releasing: "Merilis ke kliring...",
        sodHint: "Pemisahan tugas: pembuat dan pengaju usulan tidak dapat merilis pembayarannya sendiri.",
        noReleasePermHint: "Pembayaran hanya dapat dirilis oleh pengguna lain dengan wewenang persetujuan atau posting.",
        rejectTitle: "Catat Penolakan Bank (Pembalikan Dr 1120 / Cr 2100)",
        rejectReasonLabel: "Alasan Penolakan Bank",
        rejectBtn: "Tolak & Pulihkan Saldo AP",
        rejecting: "Membalikkan rilis...",
        defaultRejectReason: "Ditolak bank kliring: data rekening tujuan tidak valid",
        matchesSectionTitle: "Jejak Padanan Rekening Koran (BMK)",
        journalLabel: "Jurnal Rilis 1120",
        reversalJournalLabel: "Jurnal Pembalikan",
      },
      statusLabels: {
        DRAFT: "Draf Usulan",
        PENDING_RELEASE: "Menunggu Rilis (0 GL)",
        RELEASED: "Dirilis ke Kliring (1120)",
        PARTIALLY_RECONCILED: "Sebagian Terekonsiliasi",
        RECONCILED: "Terekonsiliasi Penuh",
        BANK_REJECTED: "Ditolak Bank (Dibalik)",
        CANCELLED: "Dibatalkan",
      },
      statementLineStatusLabels: {
        UNMATCHED: "Belum Dipadankan",
        PARTIALLY_MATCHED: "Sebagian Padan",
        MATCHED: "Sudah Padan",
        IGNORED: "Diabaikan",
      },
      matchStatusLabels: {
        POSTED: "Diposting (1120 -> 1110)",
        REVERSED: "Dibalik",
      },
      methodLabels: {
        BANK_TRANSFER_IDR: "Transfer Bank (IDR)",
        CLEARING_RTGS: "SKN / RTGS",
        BIFAST_IDR: "BI-FAST (IDR)",
      },
      errors: {
        four_eyes_violation:
          "Anda tidak dapat merilis pembayaran yang Anda buat atau ajukan sendiri.",
        release_reference_required:
          "Referensi otorisasi rilis wajib diisi sebelum memposting ke Kliring Keluar.",
        payable_payment_blocked:
          "Faktur AP yang dipilih sedang memiliki status blokir pembayaran (PAYMENT_BLOCKED).",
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
      pageTitle: "Pesanan Penjualan & Komitmen Komersial",
      lead: "Kelola penawaran draf hingga pesanan penjualan resmi dengan validasi stok tersedia, pajak keluaran efektif-tanggal, persetujuan independen, serta riwayat revisi terkunci.",
      backToOverview: "Kembali ke Ringkasan",
      refreshButton: "Segarkan",
      readOnlyBanner:
        "Mode hanya-baca: akun Anda berwenang melihat komitmen penjualan pada entitas ini, namun mutasi draf atau persetujuan memerlukan izin kelola/setujui penjualan aktif.",
      od09PolicyBanner:
        "Aturan harga pesanan: harga dan kuantitas wajib positif dengan diskon terkunci pada nol dan tanpa penimpaan batas kredit otomatis; nomor pesanan penjualan resmi diterbitkan hanya setelah persetujuan independen.",
      policyToggleShow: "Lihat Aturan Harga Pesanan",
      policyToggleHide: "Sembunyikan Aturan",
      statsAriaLabel: "Metrik ringkasan pesanan penjualan dan komitmen",
      policyCards: {
        rule1Title: "1. Kelayakan Pelanggan & Barang",
        rule1Body: "Pelanggan berstatus AKTIF dengan hak jual entitas; barang harus aktif & diizinkan untuk penjualan beserta konversi satuan pasti.",
        rule2Title: "2. Aturan Harga Pesanan",
        rule2Body: "Kuantitas dan harga satuan harus lebih dari nol. Diskon dan pengabaian batas kredit secara otomatis tidak tersedia.",
        rule3Title: "3. Ketersediaan Stok & Pajak Keluaran",
        rule3Body: "Menampilkan saldo stok tersedia tanpa memotong atau mengunci stok, disertai PPN Keluaran bertanggal efektif.",
        rule4Title: "4. Revisi Terkunci & Kontrol Pemenuhan",
        rule4Body: "Setiap persetujuan membekukan snapshot revisi secara permanen; amandemen atau pembatalan tidak dapat mengurangi kuantitas yang sudah dipesan atau dikirim.",
      },
      stats: {
        approvedTotalValue: "Komitmen Disetujui Aktif",
        pendingApprovalCount: "Antrean Empat Mata",
        approvedCount: "Pesanan Penjualan Sah",
        totalOrderedBaseQty: "Total Unit Basis Dipesan",
      },
      tabListLabel: "Navigasi panel pesanan penjualan",
      tabs: {
        orders: "Daftar & Rincian SO",
        editor: "Editor SO & Revisi",
        queue: "Antrean Persetujuan Empat Mata",
      },
      composer: {
        newDraftCta: "Buat Pesanan Penjualan Baru",
        titleCreate: "Buat Draf Pesanan Penjualan Baru (Revisi 1)",
        titleEditDraft: "Ubah Draf Pesanan Penjualan",
        titleEditAmendment: "Ubah Draf Revisi Amandemen",
        customerLabel: "Pelanggan (Entitas Aktif)",
        orderDateLabel: "Tanggal Pesanan",
        requestedDateLabel: "Target Tanggal Kirim",
        termsDaysLabel: "Termin Pembayaran (Hari)",
        customerRefLabel: "Referensi PO Pelanggan",
        customerRefPlaceholder: "PO-CUST-2026-001",
        deliveryAddressLabel: "Alamat Pengiriman Pelanggan",
        deliveryAddressPlaceholder: "Jl. Raya Industri Jababeka Blok C-12, Bekasi",
        changeReasonLabel: "Alasan Perubahan Revisi",
        changeReasonPlaceholder: "Contoh: Penyesuaian jadwal kirim dan volume baris 1",
        notesLabel: "Catatan Komersial",
        notesPlaceholder: "Syarat pengiriman atau instruksi khusus pelanggan",
        od09BannerNote: "Aturan harga pesanan aktif: diskon terkunci pada Rp 0; penimpaan batas kredit otomatis dinonaktifkan.",
        linesTitle: "Rincian Barang, Ketersediaan Stok & Pajak Keluaran",
        addLineBtn: "Tambah Baris Barang",
        removeLineBtn: "Hapus",
        colItem: "Barang Jual",
        colUom: "Satuan",
        colQty: "Kuantitas",
        colPrice: "Harga Satuan (Rp)",
        colTax: "Pajak Keluaran",
        colTotal: "Subtotal + Pajak",
        colStockAvail: "Info Stok (Basis)",
        stockAvailBadge: "Tersedia",
        stockOnHandPrefix: "Fisik:",
        stockAvailablePrefix: "Bebas:",
        noTaxOption: "Tanpa Pajak (0%)",
        subtotalLabel: "Subtotal DPP",
        taxTotalLabel: "Total PPN Keluaran",
        grandTotalLabel: "Total Komitmen SO",
        totalBaseQtyLabel: "Total Kuantitas Basis",
        saveDraftCta: "Simpan Draf SO",
        saving: "Menyimpan...",
        resetEditorBtn: "Batal / Reset Editor",
        noEligibleMaster: "Pelanggan aktif atau barang layak jual belum tersedia pada entitas ini.",
      },
      tables: {
        ordersTitle: "Buku Besar Pesanan Penjualan Entitas",
        emptyOrders: "Belum ada pesanan penjualan pada filter ini.",
        searchPlaceholder: "Cari nomor SO, draf, referensi, atau pelanggan...",
        statusFilterAll: "Semua Status",
        colOrderDoc: "Nomor SO / Draf & Tanggal",
        colCustomerRef: "Pelanggan & Pengiriman",
        colDatesTerms: "Kirim & Termin",
        colRevisionAmount: "Revisi & Nilai Total",
        colStatus: "Status & Pemenuhan",
        colAction: "Tindakan",
        detailCta: "Detail & Revisi",
        queueTitle: "Antrean Persetujuan Independen",
        emptyQueue: "Tidak ada revisi pesanan penjualan yang menunggu persetujuan saat ini.",
        submittedByPrefix: "Diajukan:",
        revPrefix: "Rev",
        baseQtyShort: "Basis:",
        taxPrefix: "PPN:",
        openRevTag: "Revisi Terbuka",
      },
      detail: {
        titlePrefix: "Rincian Pesanan Penjualan",
        closeLabel: "Tutup panel rincian",
        headerCustomer: "Pelanggan & Alamat Kirim",
        headerScheduleTerms: "Jadwal, Referensi & Termin",
        headerAmounts: "Ringkasan Nilai & Hash Snapshot",
        refPrefix: "Ref PO:",
        termsSuffix: "hari",
        requestedPrefix: "Target Kirim:",
        subtotalPrefix: "DPP:",
        taxPrefix: "PPN Keluaran:",
        hashLabel: "SHA-256 Snapshot",
        linesTitle: "Daftar Barang & Pajak Revisi",
        colLineItem: "Barang & Keterangan",
        colLineQtyBase: "Qty & Konversi Basis",
        colLinePriceTax: "Harga Satuan & Pajak",
        colLineTotal: "Jumlah Baris",
        diffTitle: "Perbandingan Perubahan dari Revisi Sebelumnya",
        diffHeaderTitle: "Perubahan Header Komersial",
        diffNoHeaderChanges: "Tidak ada perubahan kolom header komersial.",
        diffGrandTotalDelta: "Selisih Nilai Total",
        diffBaseQtyDelta: "Selisih Kuantitas Basis",
        approvalBannerDraft: "Status Draf: belum dibekukan dan belum memiliki nomor SO resmi; dapat diedit atau diajukan untuk persetujuan.",
        approvalBannerPending: "Menunggu persetujuan independen: pesanan terkunci dan tidak dapat diubah.",
        sodHint: "Pemisahan tugas: pembuat atau pengaju revisi tidak dapat menyetujui atau menolak pengajuannya sendiri.",
        noApprovePermHint: "Anda memerlukan wewenang persetujuan penjualan sebagai penyetuju independen untuk memutuskan revisi ini.",
        decisionReasonLabel: "Alasan Keputusan Persetujuan / Penolakan",
        decisionReasonPlaceholder: "Catat alasan keputusan komersial atau koreksi yang diminta",
        approveCta: "Setujui & Terbitkan SO",
        rejectCta: "Tolak Revisi",
        deciding: "Memproses Keputusan...",
        submitCta: "Ajukan Persetujuan Empat Mata",
        submitting: "Mengajukan...",
        editDraftCta: "Edit Draf Revisi Ini",
        amendTitle: "Ajukan Revisi Amandemen Baru (Rev +1)",
        amendReasonLabel: "Alasan Amandemen Komersial",
        amendReasonPlaceholder: "Contoh: Perubahan alamat gudang atau penambahan kuantitas",
        amendCta: "Buat Draf Amandemen",
        amending: "Membuat Amandemen...",
        closeOrCancelTitle: "Tutup Singkat atau Batalkan Pesanan",
        closeOrCancelReasonLabel: "Alasan Penutupan / Pembatalan Resmi",
        closeOrCancelReasonPlaceholder: "Alasan resmi pengakhiran atau pembatalan pesanan",
        closeCta: "Tutup Pesanan (Short-Close)",
        cancelCta: "Batalkan Pesanan",
        processingAction: "Memproses...",
        revisionHistoryTitle: "Pilih Revisi Terkunci / Aktif",
        selectRevLabel: "Revisi ditampilkan",
        approvedByPrefix: "Diputus:",
        diffFieldNames: {
          customer: "Pelanggan",
          orderDate: "Tanggal SO",
          requestedDeliveryDate: "Target Kirim",
          deliveryAddress: "Alamat Kirim",
          paymentTermsDays: "Termin (Hari)",
          customerReference: "Ref PO Pelanggan",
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
        PENDING_APPROVAL: "Menunggu Persetujuan",
        APPROVED: "Disetujui (Komitmen)",
        CLOSED: "Ditutup",
        CANCELLED: "Dibatalkan",
      },
      revisionStatusLabels: {
        DRAFT: "Draf",
        PENDING_APPROVAL: "Menunggu Persetujuan",
        APPROVED: "Disetujui",
        REJECTED: "Ditolak",
        SUPERSEDED: "Digantikan",
        CANCELLED: "Dibatalkan",
      },
      fulfillmentLabels: {
        NOT_APPLICABLE: "Belum Aktif",
        NOT_FULFILLED: "Belum Direservasi",
        PARTIALLY_RESERVED: "Sebagian Direservasi",
        FULLY_RESERVED: "Semua Direservasi",
        PARTIALLY_DISPATCHED: "Sebagian Dikirim",
        FULLY_DISPATCHED: "Terkirim Penuh",
        SHORT_CLOSED: "Ditutup Singkat",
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
      heading: "Pemenuhan SO, Reservasi Stok, Pick & Pengiriman",
      lead:
        "Alokasikan stok bebas terhadap pesanan penjualan resmi, konfirmasi pengambilan gudang (PCK), dan kirim pengiriman (SHP) dengan jurnal harga pokok rata-rata tertimbang.",
      backToEntityLink: "Kembali ke Ringkasan",
      refreshButton: "Segarkan",
      refreshing: "Menyegarkan...",
      loading: "Memuat antrean pemenuhan penjualan, reservasi lokasi, dan pengiriman...",
      accessDeniedHeading: "Akses Pemenuhan & Pengiriman Ditolak",
      accessDeniedBody:
        "Akun Anda tidak memiliki izin persediaan atau penjualan aktif pada entitas hukum ini.",
      readOnlyBanner:
        "Mode baca saja: Anda dapat memantau progres pemenuhan dan surat jalan pada entitas ini, namun reservasi, pengambilan, dan pengiriman memerlukan hak mengelola persediaan.",
      od10PolicyBanner:
        "Hanya stok bebas pada zona penyimpanan dan pengiriman yang dapat direservasi atau dikirim; pengiriman memotong stok dan memposting jurnal Dr 5100 HPP / Cr 1300 Persediaan.",
      policyToggleShow: "Lihat Aturan Reservasi Stok",
      policyToggleHide: "Sembunyikan Aturan",
      policyCards: {
        rule1Title: "1. Larangan Stok Tertahan & Negatif",
        rule1Body:
          "Stok karantina (QUALITY_INSPECTION), diblokir (BLOCKED), atau lot kedaluwarsa tidak memiliki ketersediaan pemenuhan dan ditolak secara deterministik.",
        rule2Title: "2. Reservasi Stok",
        rule2Body:
          "Total reservasi tidak dapat melampaui saldo bebas lokasi maupun sisa kuantitas pesanan; stok yang sudah direservasi untuk pesanan lain tidak dapat dialokasikan lagi.",
        rule3Title: "3. Pengiriman Parsial & HPP Rata-Rata Tertimbang",
        rule3Body:
          "Pengiriman mengonsumsi reservasi, menurunkan saldo fisik & reservasi secara sinkron, mencatat mutasi MOV, dan memposting jurnal GL Dr 5100 HPP / Cr 1300 Persediaan.",
        rule4Title: "4. Perlindungan Komitmen & Bukti Serah Terima",
        rule4Body:
          "SO dengan reservasi aktif atau pengiriman parsial tidak dapat dibatalkan; konfirmasi serah terima mencatat penerima dan nomor bukti POD pada surat jalan.",
      },
      statsAriaLabel: "Ringkasan metrik pemenuhan pesanan penjualan",
      stats: {
        openOrderRemainingBaseQty: "Sisa Unit SO Belum Terkirim",
        activeReservedBaseQty: "Unit Direservasi Aktif (RSV)",
        pickedReadyToDispatchBaseQty: "Unit Terambil Siap Kirim (PCK)",
        totalDispatchedCogsAmount: "Total HPP (COGS 5100) Terkirim",
      },
      tabListLabel: "Mode kerja pemenuhan dan pengiriman",
      tabs: {
        orders: "Antrean Pemenuhan SO",
        reservationsAndPicks: "Reservasi & Pick Gudang",
        shipments: "Pengiriman, HPP & Bukti Kirim",
      },
      ordersPanel: {
        title: "Pesanan Penjualan Disetujui & Alokasi Lokasi Stok Bebas",
        empty: "Belum ada pesanan penjualan berstatus Disetujui pada entitas ini.",
        colSoCustomer: "Nomor SO & Pelanggan",
        colLineItem: "Baris Barang & Kebijakan Lot",
        colProgressQty: "Dipesan · Reservasi · Terkirim",
        colAvailBins: "Lokasi & Lot Bebas (UNRESTRICTED)",
        colAction: "Tindakan",
        orderedPrefix: "Dipesan:",
        reservedPrefix: "Reservasi:",
        dispatchedPrefix: "Terkirim:",
        remainingReservePrefix: "Sisa Alokasi:",
        avgCostPrefix: "HPP Rata-rata:",
        availPrefix: "Tersedia:",
        lotPrefix: "Lot:",
        lotPolicyLabels: {
          NONE: "Tanpa Lot",
          OPTIONAL: "Lot Opsional",
          REQUIRED: "Wajib Lot",
        },
        noEligibleBins: "Tidak ada saldo UNRESTRICTED tersedia",
        reserveBtn: "Reservasi Stok",
        drawerTitlePrefix: "Alokasi Reservasi Stok untuk",
        selectLocationLotLabel: "Pilih Lokasi & Lot Stok Bebas (UNRESTRICTED)",
        reserveQtyLabel: "Kuantitas Basis Direservasi",
        notesLabel: "Catatan Reservasi Gudang",
        notesPlaceholder: "Alokasi pengiriman tahap pertama",
        submitReserveCta: "Simpan Reservasi Stok (RSV)",
        reserving: "Mereservasi...",
        cancelDrawerBtn: "Batal",
      },
      picksPanel: {
        reservationsTitle: "Reservasi Stok SO Aktif (inventory.stock_reservations)",
        emptyReservations: "Belum ada reservasi stok penjualan pada entitas ini.",
        colRsvDoc: "Nomor RSV & Status",
        colSoLineItem: "SO & Barang",
        colLocLot: "Gudang · Lokasi · Lot",
        colReservedBalances: "Direservasi · Terpakai · Sisa",
        colAction: "Tindakan",
        remainingPrefix: "Sisa RSV:",
        inPickPrefix: "Di Pick:",
        unallocPrefix: "Siap Pick:",
        releaseBtn: "Lepas RSV",
        releasing: "Melepas...",
        createPickQuickBtn: "Buat & Konfirmasi Pick (PCK)",
        creatingPick: "Membuat Pick...",
        picksTitle: "Perintah Pengambilan Gudang (fulfillment.pick_orders)",
        emptyPicks: "Belum ada dokumen pengambilan (Pick Order) pada entitas ini.",
        colPickDoc: "Nomor Pick & Tanggal",
        colSoWarehouse: "SO & Gudang",
        colPickLines: "Rincian Lokasi & Barang",
        colPickQty: "Diminta · Diambil · Terkirim",
        reqPrefix: "Diminta:",
        pickedPrefix: "Diambil:",
        dispatchedPrefix: "Terkirim:",
        remPrefix: "Sisa:",
        maxPrefix: "Maks:",
        confirmPickBtn: "Konfirmasi Pick",
        confirmingPick: "Mengonfirmasi...",
        openDispatchDrawerBtn: "Kirim Surat Jalan (SHP)",
        dispatchDrawerTitlePrefix: "Pengiriman Surat Jalan & Posting HPP dari",
        dispatchDateLabel: "Tanggal Pengiriman",
        deliveryNoteLabel: "Nomor Surat Jalan (Referensi Fisik)",
        deliveryNotePlaceholder: "mis. SJ-JKT-2026-001",
        carrierNameLabel: "Ekspedisi / Armada Pengangkut",
        carrierNamePlaceholder: "mis. Armada Internal / JNE Trucking",
        vehicleLabel: "Nomor Kendaraan / Resi",
        vehiclePlaceholder: "mis. B 9412 TCD",
        dispatchQtyLabel: "Kuantitas Basis Dikirim Sekarang",
        projectedCogsPrefix: "Estimasi Posting HPP (Dr 5100 / Cr 1300):",
        submitDispatchCta: "Sahkan Pengiriman & Posting HPP",
        dispatching: "Mengirim & Memposting...",
      },
      shipmentsPanel: {
        title: "Buku Besar Pengiriman Penjualan, Mutasi Stok & Jurnal HPP (fulfillment.shipments)",
        empty: "Belum ada pengiriman penjualan pada entitas ini.",
        colShipmentDoc: "Nomor SHP & Tanggal Kirim",
        colCustomerDelivery: "Pelanggan, Tujuan & Surat Jalan",
        colItemsQty: "Barang, Lokasi & Kuantitas Kirim",
        colCogsLedger: "Nilai HPP (COGS) & Tautan Buku Besar",
        colStatusEvidence: "Status & Bukti Serah Terima (POD)",
        colAction: "Tindakan",
        sjPrefix: "Surat Jalan:",
        movementPrefix: "Mutasi:",
        journalPrefix: "Jurnal GL:",
        podPrefix: "POD:",
        openDeliverDrawerBtn: "Konfirmasi POD",
        deliverDrawerTitlePrefix: "Konfirmasi Bukti Serah Terima Pelanggan —",
        confirmedByLabel: "Nama Penerima di Lokasi Pelanggan",
        confirmedByPlaceholder: "mis. Tari Wibowo (Bagian Penerimaan)",
        evidenceRefLabel: "Nomor Bukti Serah Terima / POD Tertandatangan",
        evidenceRefPlaceholder: "mis. POD-GRN-2026-001",
        submitDeliverCta: "Simpan Bukti Serah Terima (DELIVERED)",
        confirmingDelivery: "Menyimpan...",
      },
      statusLabels: {
        ACTIVE: "Reservasi Aktif",
        PARTIALLY_CONSUMED: "Terpakai Sebagian",
        FULFILLED: "Terpenuhi Penuh",
        RELEASED: "Dilepas",
        OPEN: "Terbuka (Menunggu Pick)",
        PICKED: "Sudah Diambil (Siap Kirim)",
        DISPATCHED: "Terkirim (Dalam Perjalanan)",
        DELIVERED: "Terkirim & Diterima (POD)",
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
      heading: "Penagihan Pelanggan, Pajak Keluaran & Piutang (AR)",
      lead:
        "Terbitkan faktur penjualan berbasis kapasitas pengiriman (SHP), tetapkan pajak keluaran entitas (PPN), posting jurnal Dr 1200 Piutang / Cr 4100 Pendapatan + Cr 2210 PPN Keluaran, dan kelola Nota Kredit.",
      backToEntityLink: "Kembali ke Ringkasan",
      refreshButton: "Segarkan",
      refreshing: "Menyegarkan...",
      loading: "Memuat kapasitas tagih pengiriman, faktur pelanggan, dan buku pembantu piutang...",
      accessDeniedHeading: "Akses Penagihan & Piutang Ditolak",
      accessDeniedBody:
        "Akun Anda tidak memiliki izin keuangan atau penjualan aktif pada entitas hukum ini.",
      readOnlyBanner:
        "Mode hanya-baca: akun Anda berwenang meninjau faktur dan buku pembantu piutang pada entitas ini, namun penyusunan draf atau posting memerlukan izin penjualan/keuangan aktif.",
      od07PolicyBanner:
        "Penagihan hanya berdasarkan kapasitas terkirim (SHP); pajak keluaran mengikuti aturan efektif-tanggal entitas dengan bukti Faktur Pajak / SKB wajib; faktur terposting tidak dapat diubah (koreksi hanya melalui Nota Kredit).",
      policyToggleShow: "Lihat Aturan Penagihan",
      policyToggleHide: "Sembunyikan Aturan",
      policyCards: {
        rule1Title: "1. Anti-Tagih Ganda Berbasis Pengiriman",
        rule1Body:
          "Faktur hanya dapat menagih sisa kuantitas pengiriman yang belum ditagih; setiap kuantitas terkirim hanya dapat ditagih satu kali.",
        rule2Title: "2. Bukti Pajak Keluaran Wajib",
        rule2Body:
          "Tarif pajak dibaca dari aturan pajak OUTPUT entitas (PPN-OUT-11 / PPN-OUT-EXEMPT); nomor Faktur Pajak atau SKB wajib sebelum posting tanpa pelaporan otomatis.",
        rule3Title: "3. Posting AR + GL",
        rule3Body:
          "Pengesahan faktur membuat jurnal seimbang Dr 1200 Piutang / Cr 4100 Pendapatan (+ Cr 2210 PPN Keluaran) serta kartu piutang AR dalam satu transaksi.",
        rule4Title: "4. Faktur Permanen & Nota Kredit Kompensasi",
        rule4Body:
          "Faktur terposting bersifat permanen dan tidak dapat diubah atau dihapus; koreksi menggunakan Nota Kredit tertaut dengan referensi Nota Retur.",
      },
      statsAriaLabel: "Ringkasan metrik penagihan pelanggan dan piutang",
      stats: {
        unbilledDispatchedQty: "Unit Terkirim Siap Ditagih",
        openDraftInvoicesCount: "Faktur Draf / Diajukan",
        postedRevenueNetTotal: "Pendapatan Terposting (Neto)",
        openReceivablesTotal: "Total Piutang Terbuka (AR)",
      },
      tabListLabel: "Mode kerja penagihan dan piutang",
      tabs: {
        billable: "Siap Ditagih (SHP)",
        invoices: "Faktur & Nota Kredit",
        receivables: "Buku Pembantu Piutang (AR)",
      },
      billablePanel: {
        title: "Baris Pengiriman Terkirim dengan Kapasitas Tagih Tersisa",
        empty: "Seluruh pengiriman pada entitas ini telah ditagih atau belum ada surat jalan terkirim.",
        colShipmentSo: "Surat Jalan (SHP) & SO",
        colCustomerItem: "Pelanggan & Barang",
        colCapacity: "Terkirim · Ditagih · Siap Tagih",
        colUnitPrice: "Harga Satuan Basis",
        colAction: "Tindakan",
        shippedPrefix: "Terkirim:",
        billedPrefix: "Tertagih:",
        eligiblePrefix: "Siap Tagih:",
        draftInvoiceBtn: "Buat Draf Faktur",
        drawerTitlePrefix: "Susun Draf Faktur Pelanggan dari",
        cancelBtn: "Batal",
        invoiceDateLabel: "Tanggal Faktur",
        dueDateLabel: "Jatuh Tempo",
        taxCodeLabel: "Kode Pajak Keluaran (OUTPUT)",
        evidenceRefLabel: "Referensi Faktur Pajak / SKB (Opsional saat Draf)",
        evidenceRefPlaceholder: "mis. FP-010.001-26.00000001",
        billQtyLabel: "Kuantitas Ditagih",
        maxPrefix: "Maks:",
        notesLabel: "Catatan Faktur",
        notesPlaceholder: "Penagihan parsial pengiriman tahap 1",
        previewSubtotal: "Subtotal DPP",
        previewTax: "Pajak Keluaran",
        previewGrandTotal: "Total Tagihan (AR)",
        submitDraftCta: "Simpan Draf Faktur",
        creatingDraft: "Menyimpan Draf...",
      },
      invoicesPanel: {
        title: "Buku Besar Faktur Penjualan & Nota Kredit (billing.customer_invoices)",
        empty: "Belum ada faktur pelanggan atau nota kredit pada entitas ini.",
        colDocType: "Dokumen & Tanggal",
        colCustomerSo: "Pelanggan & SO",
        colTaxEvidence: "Klasifikasi Pajak & Bukti",
        colAmounts: "DPP · Pajak · Total",
        colStatusLedger: "Status & Tautan GL",
        colAction: "Tindakan",
        subtotalPrefix: "DPP:",
        taxPrefix: "Pajak:",
        evidencePrefix: "Bukti:",
        journalPrefix: "Jurnal:",
        creditOfPrefix: "Kredit atas:",
        submitBtn: "Ajukan ke Keuangan",
        submitting: "Mengajukan...",
        cancelBtn: "Batalkan",
        cancelling: "Membatalkan...",
        postBtn: "Posting AR & GL",
        creditBtn: "Nota Kredit",
        postDrawerTitlePrefix: "Konfirmasi Posting Permanen Faktur",
        postWarningBanner:
          "Tindakan ini permanen (irreversible): faktur akan terkunci, jurnal GL seimbang (Dr 1200 / Cr 4100 + Cr 2210) diposting, dan kartu Piutang (AR) diterbitkan.",
        postEvidenceLabel: "Nomor Bukti Faktur Pajak / SKB (Wajib)",
        postEvidencePlaceholder: "mis. FP-010.001-26.00000001 atau SKB-2026-01",
        postPreviewHeader: "Pratinjau Jurnal GL",
        glPreviewDrAr: "Dr 1200 Piutang Usaha (AR Control)",
        glPreviewCrRevenue: "Cr 4100 Pendapatan Penjualan",
        glPreviewCrOutputVat: "Cr 2210 PPN Keluaran",
        confirmPostCta: "Sahkan & Posting Permanen",
        posting: "Memposting AR & GL...",
        creditDrawerTitlePrefix: "Terbitkan Nota Kredit Kompensasi atas",
        creditDateLabel: "Tanggal Nota Kredit",
        creditEvidenceLabel: "Referensi Nota Retur / Bukti Pajak (Wajib)",
        creditEvidencePlaceholder: "mis. NR-2026-0001",
        creditQtyLabel: "Kuantitas Dikreditkan",
        creditMaxPrefix: "Sisa:",
        creditNotesLabel: "Alasan Koreksi / Retur",
        creditNotesPlaceholder: "Penyesuaian kuantitas atau kualitas pengiriman",
        confirmCreditCta: "Sahkan & Posting Nota Kredit",
        postingCredit: "Memposting Nota Kredit...",
      },
      receivablesPanel: {
        title: "Buku Pembantu Piutang Pelanggan (ar.customer_receivables)",
        empty: "Belum ada saldo piutang pelanggan terposting pada entitas ini.",
        colArDoc: "Nomor AR & Faktur",
        colCustomer: "Pelanggan",
        colDates: "Tanggal & Jatuh Tempo",
        colOriginalCredited: "Awal · Kredit · Diterima",
        colOpenBalance: "Saldo Piutang Terbuka",
        colStatusGl: "Status & Jurnal GL",
        originalPrefix: "Awal:",
        creditedPrefix: "Kredit:",
        receivedPrefix: "Bayar:",
        duePrefix: "Tempo:",
      },
      docTypeLabels: {
        INVOICE: "Faktur Penjualan",
        CREDIT_NOTE: "Nota Kredit",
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
        CREDITED: "Dikreditkan Penuh",
      },
      errors: {
        billing_exceeds_shipped_capacity:
          "Kuantitas penagihan melebihi sisa kapasitas pengiriman (SHP) yang belum ditagih.",
        billing_tax_evidence_required:
          "Nomor bukti Faktur Pajak atau SKB fasilitas wajib diisi sebelum posting.",
        billing_credit_tax_evidence_required:
          "Referensi Nota Retur wajib diisi saat menerbitkan Nota Kredit atas faktur kena pajak.",
        billing_credit_exceeds_invoiced_qty:
          "Kuantitas Nota Kredit melebihi sisa kuantitas faktur yang dapat dikreditkan.",
        ar_credit_exceeds_open_amount:
          "Nilai Nota Kredit melebihi sisa saldo Piutang (AR) yang terbuka.",
        gl_period_closed:
          "Periode akuntansi untuk tanggal faktur/nota kredit sudah ditutup (CLOSED).",
        gl_period_not_found:
          "Periode akuntansi untuk tanggal dokumen tidak ditemukan atau tidak terbuka.",
        insufficient_entity_permission:
          "Izin entitas aktif Anda tidak mencukupi untuk operasi penagihan/posting ini.",
      },
    },
    receivables: {
      heading: "Penerimaan Pelanggan, Alokasi & Umur Piutang (AR Aging)",
      lead:
        "Impor mutasi bank masuk (CREDIT), konfirmasi penerimaan pelanggan (Dr 1110 Kas/Bank / Cr 1200 Piutang Usaha), alokasikan ke satu atau beberapa faktur terbuka sambil melacak dana belum dialokasikan, dan tinjau Umur Piutang yang terekonsiliasi dengan GL 1200.",
      backToEntityLink: "Kembali ke Ringkasan",
      refreshButton: "Segarkan",
      refreshing: "Menyegarkan...",
      loading: "Memuat mutasi bank masuk, penerimaan pelanggan, dan umur piutang...",
      accessDeniedHeading: "Akses Penerimaan & Umur Piutang Ditolak",
      accessDeniedBody:
        "Akun Anda tidak memiliki izin keuangan atau penjualan aktif pada entitas hukum ini.",
      readOnlyBanner:
        "Mode baca saja: Anda dapat meninjau penerimaan dan umur piutang pada entitas ini, namun impor mutasi, konfirmasi, alokasi, dan pembalikan memerlukan hak posting jurnal.",
      od09PolicyBanner:
        "Penerimaan wajib berasal dari mutasi bank masuk (CREDIT) anti-duplikasi; total alokasi tidak dapat melebihi penerimaan maupun saldo faktur; dana belum dialokasikan tetap tercatat eksplisit hingga dialokasikan.",
      policyToggleShow: "Lihat Aturan Alokasi Penerimaan",
      policyToggleHide: "Sembunyikan Aturan",
      policyCards: {
        rule1Title: "1. Anti-Duplikasi Mutasi Bank Masuk",
        rule1Body:
          "Setiap baris mutasi CREDIT dilindungi sidik jari digital sehingga satu transaksi bank tidak dapat diakui dua kali.",
        rule2Title: "2. Konservasi Jumlah & Dana Belum Dialokasikan",
        rule2Body:
          "Total alokasi <= nilai penerimaan dan <= sisa saldo faktur; kelebihan bayar tercatat eksplisit sebagai Saldo Belum Dialokasikan (Unapplied).",
        rule3Title: "3. Rekonsiliasi Kontrol GL 1200",
        rule3Body:
          "Saldo GL 1200 Piutang Usaha selalu seimbang dengan Total Piutang Terbuka dikurangi Total Penerimaan Belum Dialokasikan.",
        rule4Title: "4. Pembalikan Kompensasi (Reversal)",
        rule4Body:
          "Pembatalan penerimaan memposting jurnal pembalik Dr 1200 / Cr 1110, memulihkan saldo faktur, dan membuka kembali baris mutasi bank.",
      },
      statsAriaLabel: "Ringkasan metrik piutang dan rekonsiliasi GL 1200",
      stats: {
        totalOpenReceivables: "Total Piutang Terbuka",
        totalUnappliedReceipts: "Dana Belum Dialokasikan",
        netArSubledger: "Piutang Neto Buku Pembantu",
        glArControlBalance: "Saldo Kontrol GL 1200",
        glReconciledBadge: "GL 1200 = Buku Pembantu AR",
        glVarianceBadge: "Selisih Kontrol GL",
      },
      tabListLabel: "Mode kerja penerimaan dan umur piutang",
      tabs: {
        bankAndReceipts: "Mutasi Bank (CREDIT)",
        allocations: "Penerimaan & Alokasi",
        aging: "Umur Piutang (Aging)",
      },
      bankPanel: {
        title: "Mutasi Rekening Koran Masuk (Kredit Bank)",
        empty: "Belum ada baris mutasi bank masuk (CREDIT) yang diimpor pada entitas ini.",
        importCsvBtn: "Impor Mutasi Bank CSV",
        colDateRef: "Tanggal & Referensi Bank",
        colBankCounterparty: "Rekening & Pengirim",
        colAmount: "Nilai Mutasi Masuk",
        colStatus: "Status Rekonsiliasi",
        colAction: "Tindakan",
        confirmReceiptBtn: "Konfirmasi Penerimaan",
        importDrawerTitle: "Impor Mutasi Bank Masuk (CSV · Anti-Duplikasi)",
        bankAccountLabel: "Rekening Bank Entitas",
        stmtRefLabel: "Nomor Referensi Rekening Koran",
        stmtDateLabel: "Tanggal Rekening Koran",
        csvLabel: "Baris CSV (ValueDate,Direction,Amount,BankReference,Counterparty,Description)",
        submitImportCta: "Impor Baris Mutasi",
        importing: "Mengimpor...",
        cancelBtn: "Batal",
        confirmDrawerTitlePrefix: "Konfirmasi Penerimaan & Alokasi Awal —",
        customerLabel: "Identifikasi Pelanggan",
        receiptDateLabel: "Tanggal Penerimaan (GL)",
        notesLabel: "Catatan Penerimaan",
        notesPlaceholder: "Transfer masuk pelunasan faktur",
        initialAllocHeader: "Alokasi Awal ke Faktur Terbuka (Opsional — sisa menjadi Belum Dialokasikan)",
        receivedPrefix: "Diterima:",
        allocatedPrefix: "Dialokasikan:",
        unappliedPrefix: "Belum Dialokasikan:",
        openInvoicePrefix: "Terbuka:",
        noOpenInvoicesForCustomer: "Pelanggan ini belum memiliki faktur terbuka — 100% dana akan dicatat sebagai Saldo Belum Dialokasikan (Unapplied).",
        confirmReceiptCta: "Konfirmasi & Posting Dr 1110 / Cr 1200",
        confirming: "Memposting...",
      },
      receiptsPanel: {
        title: "Buku Besar Penerimaan Pelanggan & Alokasi Faktur",
        empty: "Belum ada penerimaan pelanggan terkonfirmasi pada entitas ini.",
        colReceiptDoc: "Nomor RCT & Tanggal",
        colCustomerBank: "Pelanggan & Ref Bank",
        colAmounts: "Diterima · Dialokasikan · Sisa",
        colAllocations: "Rincian Alokasi Faktur",
        colStatusGl: "Status & Jurnal GL",
        colAction: "Tindakan",
        receivedPrefix: "Diterima:",
        allocatedPrefix: "Alokasi:",
        unappliedPrefix: "Sisa:",
        bankRefPrefix: "Bank:",
        journalPrefix: "Jurnal:",
        reversalJournalPrefix: "Balik:",
        allocateBtn: "Alokasikan",
        reverseBtn: "Balikkan",
        allocateDrawerTitlePrefix: "Alokasikan Sisa Penerimaan",
        noOpenInvoicesToAllocate: "Tidak ada faktur terbuka untuk pelanggan ini saat ini.",
        confirmAllocateCta: "Simpan Alokasi Piutang",
        allocating: "Mengalokasikan...",
        reverseDrawerTitlePrefix: "Pembalikan Kompensasi Penerimaan",
        reverseDateLabel: "Tanggal Pembalikan (GL)",
        reverseReasonLabel: "Alasan Pembalikan (Wajib)",
        reverseReasonPlaceholder: "mis. Kliring ditolak / salah identifikasi pelanggan",
        confirmReverseCta: "Sahkan Pembalikan (Dr 1200 / Cr 1110)",
        reversing: "Membalikkan...",
      },
      agingPanel: {
        title: "Laporan Umur Piutang Pelanggan (AR Aging Schedule)",
        empty: "Tidak ada saldo piutang terbuka atau dana belum dialokasikan per tanggal ini.",
        asOfLabel: "Per Tanggal:",
        colCustomer: "Pelanggan",
        colCurrent: "Belum Jatuh Tempo",
        col1To30: "1–30 Hari",
        col31To60: "31–60 Hari",
        col61To90: "61–90 Hari",
        colOver90: "> 90 Hari",
        colUnapplied: "Belum Alokasi",
        colNetAr: "Piutang Neto",
        totalRowLabel: "Total Entitas",
      },
      bankStatusLabels: {
        UNMATCHED: "Belum Dikonfirmasi",
        PARTIALLY_MATCHED: "Sebagian Dikonfirmasi",
        MATCHED: "Terekonsiliasi",
      },
      receiptStatusLabels: {
        CONFIRMED: "Diterima (Belum Dialokasikan)",
        PARTIALLY_ALLOCATED: "Sebagian Dialokasikan",
        ALLOCATED: "Teralokasi Penuh",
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
      heading: "Laporan Akuntansi, Rekonsiliasi Kontrol & Tutup Buku",
      lead: "Neraca Saldo, Laba Rugi, Neraca, rekonsiliasi 5 akun kontrol GL ke subledger, penelusuran jurnal, dan tata kelola tutup buku periode.",
      backToEntity: "Kembali ke Ringkasan Entitas",
      readOnlyNotice:
        "Mode baca saja pada entitas aktif: Anda dapat meninjau laporan, menelusuri jurnal akun, dan mengekspor CSV, namun aksi tutup/kunci/buka ulang periode memerlukan izin keuangan terkait.",
      governanceTitle: "Kebijakan Saldo Awal & Pembukaan Kembali Periode (Menunggu Persetujuan)",
      governanceBody:
        "Tutup buku menutup posting pada periode terkait dan merekam bukti pemeriksaan permanen. Pembukaan kembali hanya diizinkan dari status CLOSED dengan alasan tertulis oleh pengelola konfigurasi keuangan; periode LOCKED terkunci permanen.",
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
        priorUnclosed: "Laba / (Rugi) tahun lalu belum ditutup",
        cashFlowTitle: "Arus Kas (Metode Tidak Langsung)",
        cashFlowNetIncome: "Laba / (Rugi) bersih",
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
      periodLabel: "Periode Pelaporan",
      refreshButton: "Segarkan",
      exportCsvButton: "Ekspor CSV Neraca Saldo",
      kpiTbBalanceLabel: "Total Debit / Kredit Neraca Saldo",
      kpiTbBalancedBadge: "Seimbang",
      kpiTbUnbalancedBadge: "Tidak Seimbang",
      kpiNetIncomeLabel: "Laba / (Rugi) Bersih Periode",
      kpiTotalAssetsLabel: "Total Aset (Neraca)",
      kpiControlStatusLabel: "Status 5 Akun Kontrol GL",
      kpiAllReconciled: "5/5 Terekonsiliasi",
      kpiVariancesFound: "Selisih Ditemukan",
      tabReconciliationClose: "Rekonsiliasi & Tutup Buku",
      tabTrialBalance: "Neraca Saldo (TB)",
      tabStatements: "Laba Rugi & Neraca",
      tabAgingSummary: "Ringkasan Umur AP & AR",
      reconciliationsTitle: "Rekonsiliasi 5 Akun Kontrol (GL vs Subledger)",
      reconciliationsSubtitle:
        "Membandingkan saldo buku besar terhadap subledger operasional (Kas/Bank, Piutang AR, Persediaan, GRNI, dan Hutang AP).",
      colControlAccount: "Akun Kontrol",
      colGlBalance: "Saldo GL",
      colSubledgerBalance: "Saldo Subledger",
      colVariance: "Selisih",
      colOpenItems: "Item Terbuka",
      colStatus: "Status",
      colDrilldown: "Penelusuran",
      drilldownButton: "Telusuri GL",
      periodCloseTitle: "Daftar Periode Akuntansi & Kontrol Tutup Buku",
      periodCloseSubtitle:
        "Tutup periode untuk menghentikan posting baru, kunci permanen setelah tinjauan selesai, atau buka kembali periode CLOSED dengan alasan tertulis.",
      colPeriodCode: "Periode",
      colDateRange: "Rentang Tanggal",
      colPeriodStatus: "Status",
      colCloseNote: "Catatan Terakhir",
      colActions: "Tindakan",
      closePeriodButton: "Tutup Periode",
      lockPeriodButton: "Kunci Permanen",
      reopenPeriodButton: "Buka Kembali",
      closeHistoryTitle: "Riwayat Audit Tutup Buku Periode",
      closeHistoryEmpty: "Belum ada catatan tutup buku atau pembukaan kembali pada entitas ini.",
      colReviewTime: "Waktu (WIB)",
      colReviewAction: "Aksi",
      colReviewTb: "Saldo Neraca Saldo",
      colReviewVariances: "Selisih Kontrol",
      colReviewReason: "Catatan / Alasan",
      tbTitle: "Neraca Saldo (Trial Balance)",
      tbSubtitle: "Klik baris akun untuk menelusuri seluruh jurnal sumber yang membentuk saldo periode.",
      colAccount: "Akun",
      colType: "Jenis",
      colOpeningDr: "Awal (Dr)",
      colOpeningCr: "Awal (Cr)",
      colPeriodDr: "Mutasi (Dr)",
      colPeriodCr: "Mutasi (Cr)",
      colEndingDr: "Akhir (Dr)",
      colEndingCr: "Akhir (Cr)",
      tbTotalLabel: "Total Neraca Saldo",
      tbEmpty: "Belum ada akun GL aktif pada entitas ini.",
      pnlTitle: "Laporan Laba Rugi (Profit & Loss)",
      pnlRevenueHeading: "Pendapatan",
      pnlExpenseHeading: "Beban & HPP",
      pnlTotalRevenue: "Total Pendapatan",
      pnlTotalExpense: "Total Beban",
      pnlNetIncome: "Laba / (Rugi) Bersih",
      bsTitle: "Laporan Posisi Keuangan (Neraca)",
      bsAssetHeading: "Aset",
      bsLiabilityHeading: "Liabilitas",
      bsEquityHeading: "Ekuitas",
      bsCurrentEarnings: "Laba / (Rugi) Tahun Berjalan",
      bsTotalAssets: "Total Aset",
      bsTotalLiabEquity: "Total Liabilitas & Ekuitas",
      bsBalancedBadge: "Neraca Seimbang",
      bsUnbalancedBadge: "Selisih Neraca",
      agingTitle: "Ringkasan Umur Hutang (AP) & Piutang (AR)",
      agingSubtitle: "Distribusi saldo terbuka berdasarkan jatuh tempo per tanggal akhir periode aktif.",
      agingApHeading: "Umur Hutang Usaha (AP)",
      agingArHeading: "Umur Piutang Usaha (AR)",
      agingCurrent: "Belum Jatuh Tempo",
      aging1To30: "1–30 Hari",
      aging31To60: "31–60 Hari",
      aging61To90: "61–90 Hari",
      agingOver90: "> 90 Hari",
      agingTotalOpen: "Total Terbuka",
      agingOpenCountSuffix: "dokumen terbuka",
      drilldownTitle: "Penelusuran Buku Besar Akun",
      drilldownLoading: "Memuat mutasi jurnal akun...",
      drilldownEmpty: "Tidak ada baris jurnal terposting untuk akun ini pada periode terpilih.",
      drilldownCloseButton: "Tutup Panel",
      colJournalNumber: "Nomor Jurnal",
      colPostingDate: "Tanggal",
      colSource: "Modul / Sumber",
      colDescription: "Keterangan",
      colDebit: "Debit",
      colCredit: "Kredit",
      colRunningBalance: "Saldo Berjalan",
      drawerCloseTitle: "Tutup Periode Akuntansi",
      drawerLockTitle: "Kunci Permanen Periode Akuntansi",
      drawerReopenTitle: "Buka Kembali Periode Tertutup",
      drawerNoteLabel: "Catatan Tutup Buku (Opsional)",
      drawerNotePlaceholder: "Contoh: Rekonsiliasi 5 akun kontrol selesai, siap tutup bulan.",
      drawerReasonLabel: "Alasan Pembukaan Kembali (Wajib)",
      drawerReasonPlaceholder: "Contoh: Jurnal penyesuaian faktur akhir bulan sesuai persetujuan Controller.",
      drawerSubmitClose: "Konfirmasi Tutup Periode",
      drawerSubmitLock: "Konfirmasi Kunci Permanen",
      drawerSubmitReopen: "Ajukan buka kembali",
      drawerCancel: "Batal",
      drawerBusy: "Memproses...",
      successClosed: "Periode berhasil ditutup dan bukti pemeriksaan telah direkam.",
      successLocked: "Periode berhasil dikunci secara permanen (LOCKED).",
      successReopened: "Permintaan buka kembali tersimpan dan menunggu persetujuan orang lain.",
      statusLabels: {
        OPEN: "Terbuka",
        CLOSED: "Tertutup",
        LOCKED: "Terkunci Permanen",
      },
      reconciliationStatusLabels: {
        RECONCILED: "Terekonsiliasi",
        VARIANCE: "Ada Selisih",
        UNMAPPED: "Belum Dipetakan",
      },
      actionTypeLabels: {
        CLOSED: "Ditutup",
        LOCKED: "Dikunci Permanen",
        REOPENED: "Dibuka Kembali",
      },
      accountTypeLabels: {
        ASSET: "Aset",
        LIABILITY: "Liabilitas",
        EQUITY: "Ekuitas",
        REVENUE: "Pendapatan",
        EXPENSE: "Beban",
      },
      kpiAriaLabel: "Ringkasan KPI Akuntansi",
      sourceModuleLabels: {
        DEMO_SEED: "Saldo Awal",
        MANUAL_GL: "Jurnal Manual",
        GL_REVERSAL: "Pembalikan GL",
        GL_MANUAL: "Jurnal manual GL",
        INVENTORY: "Persediaan",
        PROCUREMENT: "Pengadaan",
        AP: "Hutang Usaha (AP)",
        PAYABLES: "Hutang Usaha (AP)",
        CASH: "Kas & Bank",
        PAYMENTS: "Pembayaran & Bank",
        FULFILLMENT: "Pengiriman",
        BILLING: "Penagihan",
        AR: "Piutang Usaha (AR)",
        RECEIVABLES: "Piutang Usaha (AR)",
      },
      sourceDocumentTypeLabels: {
        OPENING_SEED: "Saldo Awal",
        MANUAL_JOURNAL: "Jurnal Umum",
        JOURNAL_ENTRY: "Entri Jurnal GL",
        JOURNAL_REVERSAL: "Jurnal Pembalik",
        PURCHASE_ORDER: "Pesanan Pembelian (PO)",
        GOODS_RECEIPT: "Penerimaan Gudang (GRN)",
        VALUED_ACCEPTANCE: "Penerimaan Bernilai",
        SUPPLIER_INVOICE: "Faktur Pemasok",
        SUPPLIER_BILL: "Tagihan Pemasok (AP)",
        SUPPLIER_RETURN: "Retur Pemasok",
        SUPPLIER_CREDIT_NOTE: "Nota Kredit Pemasok",
        SUPPLIER_PAYMENT: "Pembayaran Pemasok",
        BANK_PAYMENT_MATCH: "Rekonsiliasi Pembayaran Bank",
        BANK_PAYMENT_RECONCILIATION: "Rekonsiliasi Bank",
        BANK_PAYMENT_REJECTION: "Penolakan Bank",
        SALES_ORDER: "Pesanan Penjualan (SO)",
        SALES_SHIPMENT: "Pengiriman Penjualan",
        CUSTOMER_INVOICE: "Faktur Pelanggan",
        CUSTOMER_CREDIT_NOTE: "Nota Kredit Pelanggan",
        CUSTOMER_RECEIPT: "Penerimaan Pelanggan",
        CUSTOMER_RECEIPT_REVERSAL: "Pembalikan Penerimaan",
        BUSINESS_DOCUMENT: "Dokumen Bisnis",
        FINANCIAL_PERIOD: "Periode Akuntansi",
        OUTBOX_MESSAGE: "Pesan Outbox Integrasi",
        BANK_STATEMENT: "Mutasi Bank",
        PICK_ORDER: "Perintah Pick Gudang",
        STOCK_RESERVATION: "Reservasi Stok",
        STOCK_MOVEMENT: "Pergerakan Stok",
        RECEIPT_INSPECTION: "Inspeksi Mutu Penerimaan",
        ITEM: "Barang Katalog",
        PARTNER: "Mitra Bisnis",
        WAREHOUSE: "Gudang",
        TAX_CODE: "Kode Pajak",
        GL_ACCOUNT: "Akun Buku Besar",
        APPROVAL_CASE: "Kasus Persetujuan",
        INVITATION: "Undangan Pengguna",
        ENTITY_ACCESS_GRANT: "Izin Akses Entitas",
        REPLACEMENT_AUTHORIZATION: "Otorisasi Penggantian (RPA)",
        SUPPLIER_CREDIT: "Kredit Pemasok (SCN)",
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
      heading: "Dokumen Bisnis, Jejak Bukti & Operasional",
      lead: "Unggah dan tautkan bukti transaksi dengan verifikasi integritas, unduhan bertanda tangan, ringkasan PDF, antrean pengecualian, diagnostik outbox, dan jejak audit entitas.",
      backToEntity: "Kembali ke Ringkasan Entitas",
      readOnlyNotice:
        "Mode baca saja pada entitas aktif: Anda dapat meninjau dokumen, mengunduh dengan token bertanda tangan, dan mengekspor CSV audit, namun unggah bukti dan coba ulang outbox memerlukan izin tulis.",
      governanceTitle: "Kebijakan Retensi & Berbagi Dokumen (Menunggu Persetujuan)",
      governanceBody:
        "Semua dokumen bisnis dan tautan bukti bersifat permanen dan tidak pernah dapat mengubah fakta keuangan yang telah diposting. Tidak ada URL publik; setiap unduhan divalidasi dengan sesi aktif dan token bertanda tangan berbatas waktu.",
      kpiAriaLabel: "Ringkasan KPI Dokumen dan Operasional",
      kpiTotalDocs: "Dokumen & Bukti Tertaut",
      kpiExceptions: "Antrean Pengecualian Aktif",
      kpiAuditEvents: "Rekam Jejak Audit Entitas",
      kpiOutboxStatus: "Outbox Integrasi (Gagal / Antre)",
      kpiNoExceptions: "Tidak Ada Pengecualian",
      kpiExceptionsActive: "Perlu Tinjauan",
      kpiOutboxHealthy: "Sehat",
      kpiOutboxFailedSuffix: "gagal",
      uploadOpenButton: "Unggah & Tautkan Bukti",
      exportAuditCsvButton: "Ekspor CSV Audit",
      refreshButton: "Segarkan",
      searchPlaceholder: "Cari nomor dokumen, berkas, referensi, atau audit...",
      filterCategoryAll: "Semua Kategori",
      tabDocuments: "Dokumen & Bukti",
      tabExceptionsOutbox: "Pengecualian & Outbox",
      tabAudit: "Jejak Audit Entitas",
      drawerTitle: "Unggah Dokumen & Tautkan ke Transaksi Sumber",
      drawerFileLabel: "Pilih Berkas (PDF, PNG, JPEG, CSV, TXT · maks 5 MB)",
      drawerCategoryLabel: "Kategori Bukti",
      drawerSourceModuleLabel: "Modul Sumber",
      drawerSourceTypeLabel: "Jenis Dokumen Sumber",
      drawerSourceNumberLabel: "Nomor Dokumen Sumber",
      drawerSourceNumberPlaceholder: "Contoh: PO-2026-00001 atau INV-2026-00001",
      drawerSourceIdLabel: "ID Referensi Sumber",
      drawerSourceIdPlaceholder: "Contoh: PO-2026-00001",
      drawerNotesLabel: "Catatan Bukti (Opsional)",
      drawerNotesPlaceholder: "Contoh: Faktur Pajak tervalidasi untuk penagihan Q4.",
      drawerSubmit: "Simpan & Tautkan Bukti",
      drawerBusy: "Mengunggah...",
      drawerCancel: "Batal",
      docsTitle: "Daftar Dokumen Bisnis & Bukti Tertaut",
      docsEmpty: "Belum ada dokumen bukti yang ditautkan pada entitas ini.",
      colDocNumber: "Nomor Dokumen",
      colFile: "Berkas",
      colCategory: "Kategori",
      colSourceRef: "Referensi Sumber",
      colIntegrity: "Integritas (SHA-256)",
      colUploadedAt: "Diunggah (WIB)",
      colActions: "Tindakan",
      downloadButton: "Unduh Aman",
      pdfSummaryButton: "Ringkasan PDF",
      exceptionsTitle: "Antrean Pengecualian Operasional",
      exceptionsEmpty: "Tidak ada pengecualian operasional terbuka pada entitas ini.",
      outboxTitle: "Diagnostik Outbox Integrasi",
      outboxEmpty: "Belum ada pesan outbox pada entitas ini.",
      colTopic: "Topik",
      colStatus: "Status",
      colAttempts: "Percobaan",
      colLastError: "Kesalahan Terakhir",
      colCreatedAt: "Dibuat (WIB)",
      retryButton: "Coba Ulang",
      auditTitle: "Jejak Audit Entitas (Permanen)",
      auditEmpty: "Belum ada catatan audit yang cocok dengan filter.",
      colEventType: "Peristiwa",
      colSubject: "Subjek",
      colSummary: "Ringkasan",
      colTime: "Waktu (WIB)",
      successUploaded: "Dokumen bukti berhasil diunggah, terverifikasi integritasnya, dan ditautkan.",
      successRetried: "Pesan outbox gagal berhasil dimasukkan kembali ke antrean (PENDING).",
      categoryLabels: {
        TAX_EVIDENCE: "Bukti Pajak",
        DELIVERY_PROOF: "Bukti Kirim (POD)",
        SUPPLIER_INVOICE: "Faktur Pemasok",
        BANK_ADVICE: "Bukti Transfer Bank",
        CONTRACT: "Kontrak Komersial",
        GENERAL: "Dokumen Umum",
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
        insufficient_entity_permission: "Izin entitas aktif Anda tidak mencukupi untuk aksi dokumen ini.",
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
      heading: "Sign In to Operations",
      subtitle: "Sign in with your organization account.",
      emailLabel: "Work Email",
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
      scopeCompactBadge: "No active entity scope",
      scopeUnboundHint: "Contact an Organization Administrator to assign a tenant and entity grants.",
      scopeBoundHint: "Tenant and legal-entity scope is enforced on every request according to your access.",
      selectScope: "Select Entity",
      switchScopeLabel: "Switch legal-entity workspace",
      scopeMenuHeading: "Authorized Legal Entities",
      openDirectoryLink: "Open Workspace Directory",
      activeTag: "Active",
      signOut: "Sign out",
      signingOut: "Signing out...",
      logoutError: "Failed to sign out cleanly. Try again.",
      navTitle: "Operational Modules",
      openMenu: "Open navigation menu",
      closeMenu: "Close navigation menu",
      navItems: {
        overview: "Session Overview",
        workspaces: "Entity Workspaces",
        invitations: "Accept Invitation",
        partners: "Partners",
        catalog: "Catalogue & UoM",
        approvals: "Approvals",
        procurement: "Procurement",
        receiving: "Dock Receiving",
        returns: "Returns & Credits",
        inventory: "Inventory",
        payables: "Accounts Payable",
        payments: "Payments & Bank",
        sales: "Sales",
        fulfillment: "Fulfillment & Dispatch",
        billing: "Billing & AR",
        receivables: "Receipts & AR Aging",
        finance: "Finance & GL",
        reports: "Reports & Period Close",
        documents: "Documents & Evidence",
        admin: "Administration",
      },
      lockedSuffix: "Not granted in active entity",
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
      sessionHeading: "Session Identity & Authorization Summary",
      sessionLead: "Your account and active workspace assignments.",
      recordCardTitle: "Account Identity Record",
      fieldUser: "Display Name",
      fieldEmail: "Registered Email",
      fieldLocale: "Preferred Locale",
      fieldLastLogin: "Last Signed In (WIB)",
      fieldWorkspaceStatus: "Workspace Status",
      workspaceAccessActive: "Active",
      fieldAuthorizedCount: "Authorized Entities",
      fieldMfaStatus: "TOTP MFA Protection",
      boundaryTitle: "Your Access Boundary",
      boundaryBody:
        "Every workspace request is checked against your memberships and entity grants; data outside your access can neither be read nor changed.",
      nextStepHeading: "Legal-Entity Workspaces",
      nextStepBodyActive:
        "Open the workspace directory to enter an authorized legal entity or switch entities cleanly without stale cache.",
      nextStepBodyEmpty:
        "No active tenant membership or entity grants are assigned. Accept an invitation token or contact an admin.",
      openDirectoryCta: "Open Workspace Directory",
      loadingSession: "Checking active session...",
      errorHeading: "Unable to Verify Session",
      errorRetry: "Retry",
      errorBackToLogin: "Back to Sign In",
      search: {
        trigger: "Search pages or entities…",
        label: "Search or jump to",
        tooltip: "Search (⌘K)",
        groupPages: "Pages",
        groupEntities: "Entities",
        empty: "No results.",
        hints: "↑↓ select · ↵ open · esc close",
      },
      entityMenuHeading: "Entities",
      settings: "Settings",
    },
    stepUp: {
      title: "Re-authentication Required",
      description: "The action you attempted requires fresh identity proof on this session.",
      passwordTab: "Password",
      totpTab: "TOTP Code",
      passkeyTab: "Passkey",
      passkeyHint: "Use a passkey registered on this account to verify.",
      passwordLabel: "Account Password",
      codeLabel: "6-Digit Authenticator Code",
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
      cardTitle: "TOTP MFA Security (Elevated Approvals)",
      enabledBadge: "MFA Active",
      disabledBadge: "MFA Not Enabled",
      description: "Required before deciding approval cases under high-risk privilege escalation policy.",
      setupButton: "Generate TOTP Secret",
      setupBusy: "Generating secret...",
      sharedKeyLabel: "Authenticator Shared Secret (Base32)",
      codeLabel: "6-Digit Authenticator Code",
      codePlaceholder: "123456",
      verifyButton: "Verify & Enable MFA",
      verifyBusy: "Verifying...",
      verifiedNotice: "TOTP MFA is enabled on your account.",
      codeRequiredError: "Enter the 6-digit code from your authenticator app.",
    },
    invitations: {
      heading: "Accept Organization Invitation",
      lead: "Redeem a single-use invitation token issued by your Organization Administrator for this email.",
      cardTitle: "Legal-Entity Access Activation",
      tokenLabel: "Invitation Token",
      tokenPlaceholder: "Paste invitation token here",
      submitButton: "Accept Invitation & Activate Scope",
      submitBusy: "Validating token...",
      successTitle: "Invitation Accepted",
      successBody: "Your tenant membership and invited entity role grants are active without restoring any prior revoked grants.",
      enterGrantedEntity: "Open Granted Entity",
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
      heading: "Workspace Directory",
      lead: "Only tenants and legal entities with active membership and grants for your account are listed.",
      tenantCountLabel: "Active tenants",
      entityCountLabel: "Authorized entities",
      colCode: "Entity Code",
      colName: "Legal Entity Name",
      colEntity: "Legal Entity",
      colNpwp: "Tax ID (NPWP)",
      colFiscal: "Currency & Time Zone",
      colFiscalProfile: "Tax ID & Fiscal Context",
      colGrants: "Active Grants",
      colAction: "Action",
      enterWorkspace: "Enter Workspace",
      activeStatus: "Active",
      noNpwp: "Not registered",
      emptyTitle: "No Authorized Workspaces Assigned",
      emptyBody:
        "Your account is verified, but you hold no active tenant memberships or legal-entity access grants. Access remains denied by default.",
      emptyIdentityRef: "Authenticated Identity Reference",
      emptyGuidanceTitle: "Provisioning Workspace Access",
      emptyGuidanceStep1: "Ask an Organization Administrator to issue an entity invitation token for your account email.",
      emptyGuidanceStep2: "Once received, open Accept Invitation to activate scoped entity access.",
      openInvitationCta: "Redeem Invitation Token",
      devConsoleCta: "Development Console",
    },
    entitySheet: {
      backToDirectory: "Workspace Directory",
      contextCardTitle: "Legal Entity Profile & Fiscal Context",
      fieldTenant: "Parent Tenant",
      fieldEntityCode: "Entity Code",
      fieldEntityName: "Registered Name",
      fieldNpwp: "Tax ID (NPWP)",
      fieldCurrency: "Functional Currency",
      fieldCountryTz: "Jurisdiction & Time Zone",
      fieldEvaluatedAt: "Evaluated At (WIB)",
      permissionsCardTitle: "Effective Permissions & Module Readiness",
      colModule: "Operational Module",
      colPermission: "Permission Code",
      colReadiness: "Readiness State",
      availableState: "Available",
      permittedPlannedState: "Not yet available",
      notGrantedState: "No access",
      loadingEntity: "Loading isolated entity workspace...",
      unavailableTitle: "Workspace Scope Unavailable",
      unavailableBody:
        "The requested tenant or legal entity does not exist or is outside your active authorization.",
      forbiddenTitle: "Insufficient Entity Permission",
      forbiddenBody:
        "You can access this legal entity, but your active grants do not include the required permission.",
      returnWorkspaces: "Return to Workspace Directory",
      moduleNames: {
        overview: "Entity Overview & Governance",
        partners: "Business Partners (Suppliers & Customers)",
        catalog: "Item Catalogue & UoM Conversions",
        approvals: "Four-Eyes Approval Inbox",
        procurement: "Procurement (PO, GRN, Vendors)",
        receiving: "Dock Receiving (Unvalued)",
        returns: "Supplier Returns & Credit Notes (SRN / RPA / SCN)",
        inventory: "Inventory & Stock Ledger",
        payables: "Accounts Payable, 3-Way Match & Price Diff",
        payments: "Supplier Payments, Outbound Clearing & Bank Reconciliation",
        sales: "Sales & Invoicing",
        fulfillment: "Sales Reservation, Pick & Dispatch Fulfillment",
        billing: "Customer Billing, Output Tax & Accounts Receivable",
        receivables: "Customer Receipts, Allocation & AR Aging",
        finance: "Finance, Indonesian Tax & GL",
        reports: "Financial Statements, Control Reconciliations & Period Close",
        documents: "Business Documents, Exception Queue & Audit Trails",
        admin: "Organization Administration & Audit",
      },
    },
    approvals: {
      heading: "Four-Eyes Approval Inbox",
      lead: "Submit scoped entity grant requests or review pending cases independently. The requester cannot approve their own submission.",
      requestCardTitle: "Submit Entity Permission Request",
      policyLabel: "Approval Policy",
      policyLabels: {
        SENSITIVE_ACCESS_CHANGE: "Sensitive access change",
        HIGH_RISK_PRIVILEGE_ESCALATION: "High-risk privilege escalation (MFA)",
        PURCHASE_ORDER_COMMITMENT: "Purchase order commitment",
        SUPPLIER_BILL_POSTING: "Supplier bill posting",
        SUPPLIER_RETURN_AUTHORIZATION: "Supplier return authorization",
      },
      permissionLabel: "Requested Permission",
      reasonLabel: "Business Justification",
      reasonPlaceholder: "e.g., Needed for Q4 stock audit",
      submitButton: "Submit Approval Request",
      submitBusy: "Submitting request...",
      casesCardTitle: "Entity Approval Cases",
      emptyCases: "No approval cases recorded for this legal entity yet.",
      colCase: "Request & Policy",
      colRequester: "Requester & Decider",
      colPolicy: "Policy",
      colStatus: "Status",
      colDecisionAction: "Independent Decision",
      statusPending: "Pending Decision",
      statusApproved: "Approved",
      statusRejected: "Rejected",
      selfApprovalNotice: "Independent approval rule: you are the requester or beneficiary of this case; only another authorized approver can decide it.",
      mfaRequiredTag: "MFA Required",
      reasonRequiredError: "Enter a business justification before submitting this request.",
      decisionReasonPlaceholder: "Written approval or rejection reason...",
      decisionReasonRequired: "Enter a written reason before approving or rejecting.",
      mfaEnrollPrompt: "This policy requires TOTP MFA enrollment before you can decide requests.",
      mfaEnrollLink: "Enable MFA on Account home",
      decidedPrefix: "Decided",
      approveButton: "Approve",
      rejectButton: "Reject",
      decidingBusy: "Deciding...",
      errors: {
        four_eyes_self_approval_forbidden: "Four-eyes rule prohibits deciding your own request.",
        mfa_required: "This policy requires TOTP MFA enrollment before deciding.",
        case_already_decided: "This approval case has already been decided.",
      },
    },
    admin: {
      heading: "Entity Administration, Invitations & Audit",
      lead: "Manage tenant memberships, single-use entity invitations, grants, the audit trail, and outbox processing.",
      outboxCardTitle: "Tenant Transactional Outbox Status",
      outboxPending: "Pending",
      outboxProcessed: "Processed",
      outboxFailed: "Failed",
      dispatchOutboxButton: "Process Outbox Queue",
      dispatchBusy: "Dispatching...",
      membersCardTitle: "Tenant Members & Entity Grants",
      colMember: "Member & MFA",
      colMembershipState: "Membership Status",
      colGrants: "Active Entity Grants",
      colMemberActions: "Administration Actions",
      addPermissionLabel: "Add grant",
      grantButton: "Grant",
      suspendButton: "Suspend",
      revokeButton: "Revoke Access",
      mfaActiveTag: "MFA Active",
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
      inviteCardTitle: "Invite User to This Entity",
      inviteEmailLabel: "Recipient Email",
      inviteEmailPlaceholder: "staff@demo.athera.local",
      inviteEmailRequiredError: "Enter a valid recipient email address.",
      inviteRoleLabel: "Role Template",
      inviteExpiryLabel: "Expiry (Hours)",
      createInviteButton: "Create Invitation",
      createInviteBusy: "Issuing invitation...",
      tokenCreatedTitle: "One-Time Invitation Token Issued",
      tokenCreatedNote: "Copy this token or link now; the server stores only a fingerprint of the token, not the token itself:",
      copyTokenButton: "Copy Token",
      copiedTokenLabel: "Copied",
      openRedeemLink: "Open invitation redemption page",
      revokeInviteButton: "Revoke Invitation",
      colInviteEmail: "Invited Email",
      colInviteRole: "Role Template",
      colInviteStatus: "Status",
      colInviteExpiry: "Expires (WIB)",
      colInviteAction: "Action",
      auditCardTitle: "Entity Audit Trail",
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
      heading: "Business Partners (Suppliers & Customers)",
      lead: "Tenant-shared partner masters with per-legal-entity operational eligibility and metadata-only tax registration.",
      backToEntity: "Entity Summary",
      readOnlyNotice: "Read-only mode: you can view partner records but do not have edit rights.",
      od07MetadataNotice: "Note: NPWP and PKP status are stored strictly as master metadata; statutory Indonesian PPN/PPh rate determination applies in the tax module.",
      filterCardTitle: "Search & Filter Partners",
      searchLabel: "Search Code / Name",
      searchPlaceholder: "e.g., PT-DUAL-01 or Mitra Niaga",
      roleFilterLabel: "Partner Role",
      roleFilterAll: "All Roles",
      roleFilterSupplier: "Suppliers",
      roleFilterCustomer: "Customers",
      statusFilterLabel: "Status",
      statusFilterAll: "All Statuses",
      eligibleOnlyLabel: "Eligible in active entity only",
      createCardTitle: "Register New Business Partner",
      codeLabel: "Partner Code",
      codePlaceholder: "PT-DAGANG-01",
      legalNameLabel: "Legal Entity Name",
      legalNamePlaceholder: "PT Dagang Serba Usaha Nusantara",
      displayNameLabel: "Display Name",
      displayNamePlaceholder: "Dagang Serba Usaha",
      rolesLabel: "Commercial Roles",
      roleSupplierCheck: "Supplier (Purchasing & AP)",
      roleCustomerCheck: "Customer (Sales & AR)",
      npwpLabel: "Tax ID / NPWP (Optional)",
      npwpPlaceholder: "01.333.444.5-011.000",
      pkpLabel: "PKP Metadata",
      scopeModeLabel: "Entity Scope",
      createButton: "Save New Partner",
      createBusy: "Saving partner...",
      listCardTitle: "Tenant Business Partners",
      emptyList: "No partners match the current filter criteria.",
      colCodeName: "Code & Partner Name",
      colRoles: "Roles",
      colScopeTax: "Scope & PKP Metadata",
      colEligibility: "Active Entity Eligibility",
      colStatusAction: "Status & Actions",
      inspectButton: "Inspect & Configure",
      viewDetailsButton: "View Details",
      roleBothBadge: "Supplier & Customer",
      roleSupplierBadge: "Supplier",
      roleCustomerBadge: "Customer",
      supplierEligibleTag: "Purchasing Eligible",
      customerEligibleTag: "Sales Eligible",
      ineligibleTag: "Ineligible Here",
      detailCardTitle: "Partner Detail, Contacts & Entity Eligibility",
      deactivateButton: "Deactivate Partner",
      activateButton: "Reactivate Partner",
      scopeAllOption: "All Active Entities",
      scopeRestrictedOption: "Restricted Entities Only",
      updateScopeLabel: "Entity Scope Policy",
      updateScopeButton: "Apply Scope Mode",
      contactsTitle: "Registered Contacts",
      emptyContacts: "No contacts recorded for this partner yet.",
      contactNameLabel: "Contact Name",
      contactNamePlaceholder: "Dian Permata",
      contactRoleLabel: "Contact Role",
      contactEmailLabel: "Contact Email",
      contactEmailPlaceholder: "dian@partner.co.id",
      contactPhoneLabel: "Phone",
      contactPhonePlaceholder: "+62-21-555-0199",
      contactPrimaryLabel: "Primary contact",
      addContactButton: "Add Contact",
      addContactBusy: "Adding contact...",
      profileTitle: "Current Legal-Entity Eligibility Profile",
      profileSupplierCheck: "Allow as Supplier in this entity",
      profileCustomerCheck: "Allow as Customer in this entity",
      profileTermsLabel: "Payment Terms (Days)",
      profileNotesLabel: "Entity Policy Notes",
      profileNotesPlaceholder: "e.g., Approved vendor for Jakarta hub",
      saveProfileButton: "Save Entity Profile",
      saveProfileBusy: "Saving profile...",
      statusLabels: {
        ACTIVE: "Active",
        INACTIVE: "Inactive",
      },
      scopeLabels: {
        ALL_ENTITIES: "All Entities",
        RESTRICTED_ENTITIES: "Restricted Entities",
      },
      pkpLabels: {
        UNKNOWN: "Unknown",
        PKP: "PKP (Metadata)",
        NON_PKP: "Non-PKP",
      },
      contactRoleLabels: {
        COMMERCIAL: "Commercial / Sales",
        BILLING: "Billing / Tax",
        RECEIVING_DISPATCH: "Receiving / Dispatch",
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
        partner_role_incompatible: "Entity eligibility cannot enable a role not assigned to this partner.",
        concurrency_conflict: "Partner was modified by another session. Reload before saving.",
        insufficient_entity_permission: "You do not have permission to manage partner records in this entity.",
      },
    },
    catalog: {
      heading: "Item Catalogue & Units of Measure",
      lead: "Maintain tenant units of measure, stock-free item definitions, exact decimal conversions, and per-entity purchase/sales policies.",
      backToEntity: "Entity Summary",
      readOnlyNotice: "Read-only mode: you can view the catalog but do not have edit rights.",
      uomCardTitle: "Unit of Measure Dictionary",
      uomCodeLabel: "UoM Code",
      uomCodePlaceholder: "CTN",
      uomNameLabel: "Unit Name",
      uomNamePlaceholder: "Master Carton",
      uomScaleLabel: "Decimal Scale",
      createUomButton: "Add UoM",
      createUomBusy: "Saving UoM...",
      scaleDiscreteHint: "0 = discrete integer units (e.g. PCS); 1–6 = continuous decimals (e.g. KG)",
      createItemCardTitle: "Register New Catalogue Item",
      itemCodeLabel: "Item Code",
      itemCodePlaceholder: "ITM-CTN-01",
      itemNameLabel: "Item / Service Name",
      itemNamePlaceholder: "Corrugated Shipping Carton 60x40x40 cm",
      itemKindLabel: "Item Kind",
      baseUomLabel: "Base UoM",
      purchaseUomLabel: "Default Purchase UoM",
      salesUomLabel: "Default Sales UoM",
      scopeModeLabel: "Entity Scope",
      createItemButton: "Save Catalogue Item",
      createItemBusy: "Saving item...",
      filterCardTitle: "Search & Filter Catalogue",
      searchLabel: "Search Code / Item Name",
      searchPlaceholder: "e.g., ITM-PKG-001 or Carton",
      kindFilterLabel: "Item Kind",
      kindFilterAll: "All Kinds",
      statusFilterLabel: "Status",
      statusFilterAll: "All Statuses",
      eligibleOnlyLabel: "Eligible in active entity only",
      listCardTitle: "Tenant Item Catalogue",
      emptyList: "No catalogue items match the current filter criteria.",
      colItem: "Code & Item Name",
      colKind: "Kind",
      colUoms: "Base · Purchase · Sales",
      colEligibility: "Active Entity Policy",
      colAction: "Status & Actions",
      inspectButton: "Configure UoM & Policy",
      viewItemButton: "View UoM & Policy",
      purchaseEligibleTag: "Purchase Allowed",
      salesEligibleTag: "Sales Allowed",
      ineligibleTag: "Blocked Here",
      detailCardTitle: "Exact UoM Conversions & Entity Policy",
      deactivateButton: "Deactivate Item",
      activateButton: "Reactivate Item",
      toggleScopeButton: "Apply Scope Mode",
      conversionsTitle: "Unit Conversions to Base UoM",
      baseImplicitNote: "Base UoM implicitly converts with factor 1.",
      emptyConversions: "No extra unit conversions configured yet (base 1:1 only).",
      convUomLabel: "Source UoM",
      convFactorLabel: "Factor to Base UoM",
      convFactorPlaceholder: "24",
      addConvButton: "Save Conversion",
      addConvBusy: "Saving...",
      converterTitle: "Verify Exact Decimal Conversion",
      converterUomLabel: "From Unit",
      converterQtyLabel: "Source Quantity",
      converterQtyPlaceholder: "3",
      convertButton: "Convert to Base UoM",
      convertBusy: "Converting...",
      convertResultLabel: "Exact Base Quantity",
      convertRoundTripLabel: "Round-Trip Check",
      policyTitle: "Current Legal-Entity Eligibility Policy",
      policyPurchaseCheck: "Allow Procurement (PO) in this entity",
      policySalesCheck: "Allow Sales (SO) in this entity",
      policyNotesLabel: "Policy Notes",
      policyNotesPlaceholder: "e.g., Active for Jakarta warehouse",
      savePolicyButton: "Save Entity Policy",
      savePolicyBusy: "Saving policy...",
      statusLabels: {
        ACTIVE: "Active",
        INACTIVE: "Inactive",
      },
      kindLabels: {
        STOCKED_GOOD: "Stocked Good",
        NON_STOCK_SERVICE: "Non-Stock Service",
      },
      lotPolicyLabel: "Lot / Batch Tracking Policy",
      lotPolicyLabels: {
        NONE: "No Lot Tracking",
        OPTIONAL: "Optional Lot",
        REQUIRED: "Required Lot",
      },
      updateLotPolicyButton: "Apply Lot Policy",
      costingMethodLabel: "Inventory costing method",
      costingMovingAverage: "Moving average",
      costingFifo: "FIFO",
      costingStandard: "Standard cost",
      costingMethodLocked: "Locked since the first valued movement",
      applyCostingMethod: "Save method",
      scopeLabels: {
        ALL_ENTITIES: "All Entities",
        RESTRICTED_ENTITIES: "Restricted Entities",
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
        fractional_discrete_base_quantity: "Conversion produces a fractional quantity for a discrete scale-0 base UoM.",
        unsupported_uom_conversion: "No active conversion is registered between this item and unit.",
        concurrency_conflict: "Item was modified by another session. Reload before saving.",
        insufficient_entity_permission: "You do not have permission to manage catalog items in this entity.",
        unlotted_stock_prevents_required_lot_policy:
          "Existing unlotted stock prevents switching this item to required lot tracking.",
        non_stock_item_cannot_enable_lot_tracking: "Non-stock service items cannot enable lot tracking.",
      },
    },
    finance: {
      heading: "Financial Configuration & General Ledger",
      lead: "Entity chart of accounts, fiscal periods, subledger account mappings, effective-dated tax codes, and immutable balanced journal postings.",
      backToEntity: "Entity Overview",
      readOnlyNotice: "Read-only mode: you can view financial data but cannot change configuration or post journals.",
      governanceNotice: "Tax and period policy notice: tax rules are unreviewed configurable templates, and statutory numbering and calendar policies await review with the tax advisor.",
      errorBlockedAccount: "Account: {account}.",
      tabJournals: "Journals & Ledger",
      tabCoaMappings: "Chart of Accounts & Mappings",
      tabPeriodsTax: "Periods & Tax Rules",
      composerTitle: "Submit Balanced Journal",
      draftBadge: "Draft — Unposted",
      postingDateLabel: "Posting Date",
      sourceKeyLabel: "Source Key",
      sourceKeyPlaceholder: "manual:jrn-2026-11-01",
      memoLabel: "Journal Description",
      memoPlaceholder: "Jakarta office operating expense",
      lineAccountLabel: "Posting Account",
      lineDescLabel: "Line Memo",
      lineDescPlaceholder: "Line detail",
      lineDebitLabel: "Debit (IDR)",
      lineCreditLabel: "Credit (IDR)",
      addLineButton: "Add Line",
      removeLineLabel: "Remove Line",
      totalDebitLabel: "Total Debit",
      totalCreditLabel: "Total Credit",
      deltaLabel: "Variance",
      balancedTag: "Balanced (Ready)",
      unbalancedTag: "Unbalanced",
      postJournalButton: "Commit Balanced Journal",
      postJournalBusy: "Submitting journal...",
      ledgerTitle: "Posted Ledger Entries",
      searchPlaceholder: "Search journal number, description, or source key",
      periodFilterAll: "All Periods",
      kindFilterAll: "All Entry Kinds",
      emptyJournals: "No journal entries match the active filters.",
      colJournalNumber: "Number & Kind",
      colDatePeriod: "Date & Period",
      colDescriptionSource: "Description & Source",
      colDebitCredit: "Debit / Credit (IDR)",
      colStateAction: "Status & Inspect",
      linesUnitLabel: "lines",
      postedBadge: "Posted",
      reversedBadge: "Reversed",
      reversalEntryBadge: "Reversal",
      manageButton: "Inspect & Reverse",
      viewOnlyButton: "View Lines & Source",
      detailTitle: "Journal Lines & Source Traceability",
      sourceTraceLabel: "Posting Source",
      payloadHashLabel: "Payload Hash",
      viewOriginalJournalButton: "View Original Journal",
      viewReversalJournalButton: "View Reversal Journal",
      colLineAccount: "Account",
      colLineMemo: "Line Memo",
      colLineDebit: "Debit (IDR)",
      colLineCredit: "Credit (IDR)",
      reverseSectionTitle: "Compensating Reversal",
      reverseDateLabel: "Reversal Posting Date",
      reverseReasonLabel: "Written Reversal Reason",
      reverseReasonPlaceholder: "Correction for misclassified expense",
      reverseButton: "Post Reversal Journal",
      reverseBusy: "Posting reversal...",
      coaTitle: "Entity Chart of Accounts",
      addAccountTitle: "Create New GL Account",
      accountCodeLabel: "Account Code",
      accountNameLabel: "Account Name",
      accountTypeLabel: "Account Type",
      accountCategoryLabel: "Category",
      parentAccountLabel: "Parent Account",
      noParentOption: "No Parent (Top Level)",
      allowPostingCheck: "Allow direct ledger postings (non-header)",
      controlAccountCheck: "Subledger control account",
      createAccountButton: "Save GL Account",
      createAccountBusy: "Saving account...",
      headerGroupTag: "Header Group",
      postableTag: "Postable",
      controlTag: "Control",
      deactivateAccountButton: "Deactivate",
      activateAccountButton: "Activate",
      mappingsTitle: "Mandatory Subledger Account Mappings (13 Purposes)",
      colPurpose: "Posting Purpose",
      colMappedAccount: "Mapped Account",
      colMappingAction: "Action",
      saveMappingButton: "Save",
      periodsTitle: "Entity Fiscal Periods",
      addPeriodTitle: "Open New Fiscal Period",
      periodCodeLabel: "Period Code",
      fiscalYearLabel: "Fiscal Year",
      periodNumberLabel: "Period #",
      startDateLabel: "Start Date",
      endDateLabel: "End Date",
      createPeriodButton: "Open Period",
      createPeriodBusy: "Opening period...",
      periodCloseStripTitle: "Period Closing Controls",
      dateRangeMobileLabel: "Date Window",
      closePeriodNoteLabel: "Close Note",
      closePeriodNotePlaceholder: "Monthly close",
      closePeriodButton: "Close Period",
      lockPeriodButton: "Hard Lock",
      taxCodesTitle: "Effective-Dated Tax Code Matrix",
      addTaxCodeTitle: "Create Configurable Tax Code",
      taxCodeLabel: "Tax Code",
      taxNameLabel: "Tax Rule Name",
      taxFamilyLabel: "Tax Family",
      taxDirectionLabel: "Direction",
      taxTreatmentLabel: "Treatment",
      nominalRateLabel: "Nominal Rate (%)",
      dppNumeratorLabel: "DPP Numerator",
      dppDenominatorLabel: "DPP Denominator",
      effectiveFromLabel: "Effective From",
      taxAccountLabel: "GL Tax Account",
      noAccountOption: "Not directly linked",
      requiresEvidenceCheck: "Requires documentary evidence",
      requiresNpwpCheck: "Requires counterparty NPWP",
      taxNoteLabel: "Reference Note",
      createTaxButton: "Save Tax Code",
      createTaxBusy: "Saving tax code...",
      taxPreviewTitle: "Explicit Tax Determination Preview",
      selectTaxCodeOption: "— Select explicitly —",
      taxPreviewCodeLabel: "Select Explicit Tax Code",
      taxPreviewAmountLabel: "Gross Transaction Amount (IDR)",
      taxPreviewDateLabel: "Transaction Date",
      taxPreviewNpwpCheck: "Counterparty has valid NPWP",
      taxPreviewEvidenceCheck: "Documentary evidence (Faktur / FTZ) provided",
      taxPreviewButton: "Evaluate Tax & Base",
      taxPreviewBusy: "Evaluating...",
      taxPreviewBaseLabel: "Taxable Base (DPP)",
      taxPreviewTaxLabel: "Computed Tax Amount",
      taxPreviewRateLabel: "Effective Rate",
      taxPreviewBlockedLabel: "Compliance Gate",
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
        INVENTORY_ASSET: "Inventory Asset",
        GRNI_CLEARING: "GRNI Accrual Clearing",
        AP_TRADE_CONTROL: "Accounts Payable Control",
        AR_TRADE_CONTROL: "Accounts Receivable Control",
        PURCHASE_PRICE_VARIANCE: "Purchase Price Variance",
        PPN_INPUT_TAX: "PPN Input Tax Receivable",
        PPN_OUTPUT_TAX: "PPN Output Tax Payable",
        PPH_WITHHOLDING_PAYABLE: "PPh Withholding Payable",
        BANK_OUTBOUND_CLEARING: "Bank Outbound Clearing",
        BANK_MAIN_OPERATING: "Main Operating Cash / Bank",
        SALES_REVENUE_DEFAULT: "Default Sales Revenue",
        COGS_DEFAULT: "Default Cost of Goods Sold",
        RETAINED_EARNINGS: "Retained Earnings",
        UNBILLED_RECEIVABLE: "Unbilled Receivables",
        DEFERRED_REVENUE: "Deferred Revenue",
        PREPAID_EXPENSE: "Prepaid Expenses",
        INTERCOMPANY_DUE_FROM: "Intercompany Due From",
        INTERCOMPANY_DUE_TO: "Intercompany Due To",
      },
      accountCategoryLabels: {
        HEADER_GROUP: "Header Group (Non-Posting)",
        UNBILLED_RECEIVABLE: "Unbilled Receivables",
        DEFERRED_REVENUE: "Deferred Revenue",
        PREPAID_EXPENSE: "Prepaid Expenses",
        INTERCOMPANY_DUE_FROM: "Intercompany Due From",
        INTERCOMPANY_DUE_TO: "Intercompany Due To",
        CASH_BANK: "Cash & Bank",
        BANK_OUTBOUND_CLEARING: "Bank Outbound Clearing",
        ACCOUNTS_RECEIVABLE: "Accounts Receivable",
        INVENTORY_ASSET: "Inventory Asset",
        TAX_RECEIVABLE: "Input Tax Receivable",
        GRNI_ACCRUAL: "GRNI Accrual",
        ACCOUNTS_PAYABLE: "Accounts Payable",
        TAX_PAYABLE: "Output Tax Payable",
        WITHHOLDING_TAX_PAYABLE: "Withholding Tax Payable",
        EQUITY_CAPITAL: "Equity Capital",
        SALES_REVENUE: "Sales Revenue",
        COGS_EXPENSE: "Cost of Goods Sold",
        PURCHASE_PRICE_VARIANCE: "Purchase Price Variance",
        OPERATING_EXPENSE: "Operating Expense",
        GENERAL: "General",
      },
      taxFamilyLabels: {
        PPN: "PPN (Value-Added Tax)",
        PPH: "PPh (Withholding Income Tax)",
      },
      taxDirectionLabels: {
        INPUT: "Input Tax",
        OUTPUT: "Output Tax",
        WITHHOLDING: "Withholding",
      },
      taxTreatmentLabels: {
        STANDARD_TAXABLE: "Standard Taxable Rate",
        SPECIAL_DPP_11_12: "Special Taxable Base (11/12 DPP)",
        ZERO_RATED: "Zero-Rated / Export",
        EXEMPT: "Exempt",
        NOT_COLLECTED_FACILITY: "Not Collected (Special Facility)",
        WITHHOLDING_DEDUCTION: "Withholding Deduction",
      },
      taxReviewLabels: {
        UNREVIEWED_CONFIGURABLE: "Configurable Template (Awaiting Review)",
        REVIEWED_INTERNAL: "Internally Reviewed",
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
        blocker_retained_earnings_unmapped: "Retained Earnings account is not mapped",
      },
      journalRequests: {
        sectionTitle: "Journal requests",
        sectionLead: "Requests wait for approval by another person before a journal is posted.",
        referenceLabel: "Reference",
        referencePlaceholder: "JRN-MANUAL-2026-11-001",
        autoReverseLabel: "Auto-reversal date (optional)",
        autoReverseHint: "Leave blank when this journal must not reverse automatically in the next period.",
        adjustmentPeriodLabel: "Post to adjustment period (31 Dec)",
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
        accountCodeRequired: "Enter a GL account code (2–32 characters).",
        accountNameRequired: "Enter a GL account name.",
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
        unsupported_currency_mvp: "Ledger postings currently require the entity's functional currency.",
        period_not_found_for_date: "No fiscal period is configured covering this posting date.",
        period_closed: "This fiscal period is closed or locked and rejects new postings.",
        duplicate_posting_source_conflict: "This source key is already used with a different payload.",
        account_not_postable: "Header or non-postable accounts cannot receive journal lines or mappings.",
        account_inactive: "Inactive GL accounts cannot be used for posting.",
        foreign_or_missing_account: "GL account was not found in this legal entity.",
        mapping_account_type_mismatch: "Account type does not satisfy the selected mapping purpose.",
        gl_account_code_conflict: "GL account code already exists in this legal entity.",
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
        insufficient_entity_permission: "You do not hold required finance permissions on this entity.",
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
      pageTitle: "Purchase Orders (PO), Revisions & Four-Eyes",
      backToOverview: "Entity Overview",
      loadErrorTitle: "Failed to load Procurement & PO workspace",
      retryButton: "Reload Data",
      readOnlyBanner: "Read-only mode: you can view procurement data but cannot create drafts, revisions, or approve.",
      governanceNotice: "Receiving policy: overdelivery tolerance is locked at 0% (exact quantity) and every commitment requires independent approval.",
      tabListLabel: "Purchase Order Navigation",
      tabs: {
        list: "PO Register & Detail",
        editor: "Create & Edit PO Draft",
      },
      searchPlaceholder: "Search PO, draft, or destination...",
      allStatusesOption: "All PO Statuses",
      poListHeading: "Entity Purchase Orders Register",
      emptyList: "No Purchase Orders match the current filter in this entity.",
      colPoNumber: "PO / Draft Number",
      colSupplier: "Supplier & Destination",
      colDates: "Dates & Terms",
      colRevision: "Revision",
      colTotals: "Total & Base Qty",
      colStatus: "Status & Receiving",
      colAction: "Inspect",
      orderDateShort: "Order Date",
      expectedDateShort: "Expected",
      revisionPrefix: "Rev",
      openDraftBadge: "Open revision",
      openQtySuffix: "open",
      manageActionButton: "Manage & Revise",
      pendingSelfActionButton: "View Status",
      reviewActionButton: "Review & Decide",
      readOnlyActionButton: "Inspect Lines & History",
      selectPoPrompt: "Select a Purchase Order row above to inspect immutable revision snapshots, comparison diffs, and commitment controls.",
      detailHeadingPrefix: "Purchase Order Detail",
      snapshotHashLabel: "Snapshot Hash:",
      destinationLabel: "Delivery Destination:",
      termsLabel: "Payment Terms:",
      termsDaysSuffix: "days",
      toleranceLabel: "Tolerance Policy:",
      createdByLabel: "Created by user:",
      submittedByLabel: "Submitted for four-eyes by:",
      decidedByLabel: "Decision recorded by:",
      changeReasonLabel: "Revision Change Reason:",
      notesLabel: "Commercial Notes:",
      commitmentHeading: "Receiving Commitment Summary (No Stock Posting)",
      orderedBaseLabel: "Approved Ordered Base Qty",
      acceptedBaseLabel: "Valued Accepted",
      remainingOpenLabel: "Remaining Open Commitment",
      receivingProgressLabel: "Receiving Progress",
      downstreamRefsLabel: "Downstream References:",
      revisionHistoryLabel: "PO Snapshot Revisions",
      frozenBadge: "Frozen Snapshot",
      editableBadge: "Editable Draft",
      lineTableHeading: "Line Items & Tax Snapshots",
      colLineNo: "#",
      colItem: "Item Code & Name",
      colQtyUom: "Order Qty & UoM",
      colBaseConversion: "Base Unit Conversion",
      colUnitPrice: "Unit Price",
      colTax: "Tax",
      colLineTotal: "Line Subtotal",
      subtotalLabel: "Commercial Subtotal:",
      ppnTotalLabel: "Input VAT (PPN) Total:",
      whtTotalLabel: "Estimated Withholding Tax:",
      grandTotalLabel: "Gross Commitment Total:",
      diffHeading: "Approval Comparison Diff",
      diffHeaderTitle: "Commercial Header Changes",
      diffLinesTitle: "Line Item Changes (Matched by Lineage Key)",
      diffTotalDeltaLabel: "Grand Total Delta:",
      diffBaseQtyDeltaLabel: "Base Qty Delta:",
      diffNoHeaderChanges: "No commercial header field changes versus baseline revision.",
      colDiffLineKey: "Line Key",
      colDiffChange: "Change",
      colDiffPrevious: "Previous Baseline",
      colDiffCurrent: "Current Revision",
      colDiffSubtotal: "Subtotal Change",
      stickyBarHeading: "Four-Eyes Commitment & Lifecycle Controls",
      selfApprovalBlockedBanner: "Independent approval control: you submitted this revision, so approval controls are locked. Ask an independent authorized approver to decide.",
      pendingApprovalNote: "This revision snapshot is permanently frozen pending independent four-eyes review.",
      decisionReasonLabel: "Four-Eyes Decision Reason",
      decisionReasonPlaceholder: "Pricing & terms verified",
      approveRevisionButton: "Approve PO Revision",
      approveRevisionBusy: "Approving...",
      rejectRevisionButton: "Reject Revision",
      rejectRevisionBusy: "Rejecting...",
      editDraftButton: "Resume Draft Edit",
      submitRevisionButton: "Freeze & Submit for Approval",
      submitRevisionBusy: "Submitting...",
      amendmentHeading: "Create Amendment Revision from Approved PO",
      amendmentReasonLabel: "Amendment / Revision Reason",
      amendmentReasonPlaceholder: "Reason for price / qty update",
      createAmendmentButton: "Create Draft Amendment",
      createAmendmentBusy: "Creating Revision...",
      shortCloseHeading: "Authorize Remaining Commitment Close (Short-Close)",
      closeReasonLabel: "Short-Close Justification",
      closeReasonPlaceholder: "e.g., Supplier discontinued remaining units by mutual agreement",
      shortCloseButton: "Short-Close Remaining Commitment",
      shortCloseBusy: "Closing...",
      cancelPoHeading: "Cancel Purchase Order (No Downstream Receipts)",
      cancelReasonLabel: "Cancellation Reason",
      cancelReasonPlaceholder: "e.g., Cancelled prior to supplier dispatch",
      cancelPoButton: "Cancel PO",
      cancelPoBusy: "Cancelling...",
      cancelBlockedNote: "Downstream receiving or billing references exist, so cancellation/deletion is blocked; use authorized Short-Close instead.",
      terminalPoControlNote: "This purchase order commitment is in a terminal state (Closed / Cancelled); revision snapshots remain permanently locked with no further mutation actions.",
      editorCreateTitle: "Draft New Purchase Order",
      editorEditDraftTitle: "Edit Draft Purchase Order Revision",
      supplierLabel: "Entity-Eligible Supplier",
      selectSupplierOption: "— Select Active Supplier —",
      orderDateLabel: "Order Date",
      expectedDateLabel: "Expected Delivery",
      destinationInputLabel: "Delivery Destination",
      destinationPlaceholder: "Jakarta Central Warehouse",
      termsInputLabel: "Payment Terms (Days)",
      toleranceSelectLabel: "Overdelivery Tolerance Policy",
      editorNotesLabel: "PO Commercial Notes",
      editorNotesPlaceholder: "Delivery instructions, warranty terms, or quotation ref",
      editorChangeReasonLabel: "Revision Change Reason",
      editorChangeReasonPlaceholder: "Summarize pricing, quantity, or schedule updates",
      linesSectionHeading: "Purchase Lines (UoM Conversion & Explicit Tax)",
      addLineButton: "Add Line Item",
      removeLineButton: "Remove Line",
      lineItemLabel: "Catalogue Item",
      selectItemOption: "— Select Purchase-Eligible Item —",
      lineUomLabel: "Order UoM",
      lineQtyLabel: "Order Qty",
      linePriceLabel: "Unit Price (IDR)",
      lineTaxLabel: "Tax Code",
      noTaxOption: "No Tax",
      lineDescLabel: "Line Description",
      lineDescPlaceholder: "Line notes or packaging details",
      linePreviewBasePrefix: "Base Qty:",
      linePreviewTaxPrefix: "Tax:",
      od01NoticeLine: "Excess delivery tolerance locked at 0% on all lines.",
      saveDraftOnlyButton: "Save Draft",
      saveAndSubmitButton: "Save & Submit for Approval",
      editorBusy: "Saving PO...",
      cancelEditorButton: "Back to PO List",
      poStatusLabels: {
        DRAFT: "Draft",
        PENDING_APPROVAL: "Pending Approval",
        APPROVED: "Approved",
        CLOSED: "Closed",
        CANCELLED: "Cancelled",
      },
      revisionStatusLabels: {
        DRAFT: "Draft",
        PENDING_APPROVAL: "Pending Approval",
        APPROVED: "Approved",
        REJECTED: "Rejected",
        SUPERSEDED: "Superseded",
        CANCELLED: "Cancelled",
      },
      receivingProgressLabels: {
        NOT_APPLICABLE: "Not Applicable",
        NOT_RECEIVED: "Not Received",
        PARTIALLY_RECEIVED: "Partially Received",
        FULLY_RECEIVED: "Fully Received",
        SHORT_CLOSED: "Short-Closed",
      },
      diffChangeLabels: {
        ADDED: "Added",
        MODIFIED: "Modified",
        REMOVED: "Removed",
        UNCHANGED: "Unchanged",
      },
      headerFieldLabels: {
        supplier: "Supplier",
        orderDate: "Order Date",
        expectedDeliveryDate: "Expected Delivery",
        deliveryDestination: "Delivery Destination",
        paymentTermsDays: "Payment Terms (Days)",
      },
      itemKindLabels: {
        STOCKED_GOOD: "Stocked Good",
        NON_STOCK_SERVICE: "Service / Non-Stock",
      },
      validation: {
        supplierRequired: "Select an eligible active supplier for this legal entity.",
        orderDateRequired: "Choose an order date.",
        expectedDateBeforeOrder: "Expected delivery date cannot precede the order date.",
        destinationRequired: "Enter a delivery warehouse or destination.",
        paymentTermsInvalid: "Payment terms must be an integer between 0 and 365 days.",
        linesRequired: "Add at least one valid purchase order line item.",
        lineItemRequired: "Each line requires selecting an eligible catalogue item.",
        lineQtyInvalid: "Order quantity must be greater than zero.",
        linePriceInvalid: "Unit price must be greater than zero.",
        decisionReasonRequired: "Provide a written four-eyes approval or rejection reason.",
        amendmentReasonRequired: "Enter a written reason for creating the amendment revision.",
        closeReasonRequired: "Enter a written justification for short-closing the PO.",
        cancelReasonRequired: "Enter a written reason for cancelling this PO.",
      },
      errors: {
        supplier_not_eligible_for_entity: "Selected partner is inactive or restricted from supplying this legal entity.",
        item_not_eligible_for_entity_purchase: "Selected item is inactive or restricted from purchasing in this entity.",
        unsupported_uom_conversion: "No active UoM conversion factor exists for the selected item and unit.",
        fractional_discrete_base_quantity: "Discrete base quantity cannot evaluate to a fractional decimal.",
        od01_overdelivery_tolerance_blocked: "Non-zero excess delivery tolerance or unlimited flags are blocked until the policy is approved.",
        four_eyes_self_approval_forbidden: "Independent approval prohibits approving or deciding your own submitted PO revision.",
        approval_already_decided: "This purchase order approval request has already been decided.",
        po_revision_frozen_immutable: "This revision snapshot is permanently frozen; create a new revision instead.",
        po_has_downstream_references: "PO already has downstream references and cannot be cancelled; use Short-Close.",
        po_has_open_revision_before_close: "Decide or cancel open draft/pending revisions before short-closing.",
        po_open_revision_exists: "An open draft or pending approval revision already exists for this PO.",
        duplicate_po_number: "This PO number already exists inside this legal entity.",
        po_delete_forbidden: "Purchase orders are immutable and cannot be deleted; use Cancel or Short-Close.",
        counterparty_npwp_required_for_rate: "Selected tax rule requires a valid supplier NPWP.",
        tax_code_not_effective_on_date: "Selected tax code is inactive on this PO order date.",
        insufficient_entity_permission: "Your active grants do not permit this procurement or approval operation.",
      },
    },
    receiving: {
      pageTitle: "Dock Receiving & Stock Acceptance",
      backToOverview: "Entity Overview",
      loadErrorTitle: "Failed to load Dock Receiving workspace",
      retryButton: "Reload Data",
      readOnlyBanner:
        "Read-only mode: Your role can monitor dock arrivals and inspection history without recording receipts or releasing custody.",
      gateOneZeroValuationBanner:
        "Dock receiving is unvalued: physical arrivals, dock holds, unvalued rejections, and dock releases create no inventory valuation or journal postings.",
      od01PolicyBanner:
        "Excess delivery tolerance is locked at 0%. Quantities exceeding approved PO commitments stay held at the dock and blocked from release until a PO amendment is approved.",
      tabListLabel: "Dock Receiving Navigation",
      tabs: {
        ledger: "Dock Receipt Register",
        arrival: "Record Dock Arrival",
      },
      stats: {
        totalReceipts: "Total GRNs",
        deliveredBase: "Delivered Physical (Base)",
        heldBase: "Held / Pending Check",
        releasedBase: "Released for stock acceptance",
        rejectedBase: "Rejected Unvalued",
        linkedGlJournals: "GL / GRNI Journals Posted",
      },
      filterSearchLabel: "Search GRN, PO, Delivery Note, Supplier",
      filterSearchPlaceholder: "Search GRN, PO, Delivery Note...",
      filterStatusLabel: "Filter GRN Status",
      allStatusesOption: "All Statuses",
      refreshButton: "Refresh",
      registerCardTitle: "Dock Arrivals & Custody Register",
      emptyLedgerTitle: "No Dock Receipts Recorded",
      emptyLedgerBody:
        "No physical dock arrivals exist in this legal entity yet. Record a supplier delivery against an approved PO using Record Dock Arrival.",
      colReceipt: "GRN & Delivery Note",
      colPoAndSupplier: "Approved PO & Supplier",
      colStationAndDate: "Station & Arrival Date",
      colQuantities: "Quantity Split (Base)",
      colStatus: "Arrival Status",
      colAction: "Action",
      openDetailButton: "Inspect",
      activeDetailButton: "Inspecting",
      arrivalCardTitle: "Record Physical Arrival at Receiving Dock",
      arrivalNoEligiblePosTitle: "No Approved POs Eligible for Receiving",
      arrivalNoEligiblePosBody:
        "Dock receiving is open only for purchase orders with an approved open revision containing stocked goods.",
      arrivalOpenPoModuleHint: "Approve the purchase order revision in Procurement before recording arrival.",
      poSelectorLabel: "Select Approved Purchase Order",
      poSelectorPlaceholder: "Choose delivered PO...",
      deliveryNoteLabel: "Supplier Delivery Note (Surat Jalan)",
      deliveryNotePlaceholder: "e.g. SJ-2026-1118-01",
      receivedDateLabel: "Arrival Date",
      receivingStationLabel: "Receiving Dock / Station",
      receivingStationPlaceholder: "e.g. Jakarta Main Dock · Bay 2",
      vehicleRefLabel: "Vehicle / Seal Ref (Optional)",
      vehicleRefPlaceholder: "e.g. B 9104 UX · Seal A-09",
      documentRefLabel: "Delivery Note Document Ref (Optional)",
      documentRefPlaceholder: "e.g. SCAN-SJ-001.pdf",
      arrivalNotesLabel: "Dock Arrival Notes (Optional)",
      arrivalNotesPlaceholder: "e.g. Partial batch 1 delivery, carrier seal intact",
      arrivalLinesHeading: "PO Lines & Physically Delivered Quantities",
      colPoLine: "Line & Stock Item",
      colOrderedRemaining: "Ordered & Remaining Cap",
      colDeliveredQty: "Delivered Qty & UoM",
      colArrivalFlags: "Initial Flag & Reason",
      deliveredQtyPlaceholder: "0",
      uomSelectLabel: "UoM",
      flagForInspectionLabel: "Hold initially for dock inspection",
      discrepancyReasonLabel: "Discrepancy / Condition Code",
      discrepancyNotesPlaceholder: "Discrepancy or packaging damage notes...",
      conditionEvidencePlaceholder: "Photo or inspection memo reference...",
      arrivalConvertedBasePrefix: "Converted base quantity",
      arrivalOd01ExcessPreview:
        "Excess delivery warning: delivered quantity exceeds remaining PO commitment by {excess} {uom}. Excess must remain held at dock or be rejected unvalued upon inspection.",
      submitArrivalButton: "Record Dock Arrival (Unvalued)",
      submitArrivalBusy: "Recording arrival...",
      arrivalSuccessPrefix: "Dock arrival recorded:",
      arrivalReplaySuffix: "(Repeat submission confirmed — no duplicates created)",
      detailCardTitle: "GRN Detail & Dock Custody Inspection",
      loadingDetail: "Loading receipt details...",
      selectReceiptPromptTitle: "Select a Dock Receipt",
      selectReceiptPromptBody:
        "Select a row in the Dock Receipt Register to inspect base-quantity conservation, adjust custody splits, and audit the dock custody history.",
      fieldReceiptNumber: "Receipt Number (GRN)",
      fieldPoRef: "Frozen PO Reference",
      fieldSupplier: "Supplier Snapshot",
      fieldDeliveryNote: "Delivery Note (SJ)",
      fieldStation: "Dock & Arrival Date",
      fieldVehicleRef: "Vehicle / Seal",
      fieldDocumentRef: "Document Evidence",
      fieldFinancialPosting: "Arrival Accounting Impact",
      noGlPostingBadge: "Zero GL / GRNI Postings",
      fieldReceivedBy: "Recorded By",
      fieldLineCustody: "Per-Line Custody & Base Quantity Conservation",
      colCustodyLine: "Item Line & UoM",
      colBaseSplit: "Delivered / Pending / Held / Released / Rejected",
      colValuedAccepted: "Valued Accepted",
      colOd01Excess: "Cap & Excess Delivery",
      dockCheckFormHeading: "Record Dock Inspection & Custody Disposition",
      dockCheckReadOnlyNote:
        "Read-only mode active; custody disposition controls are disabled for your role.",
      conservationFormulaLabel: "Conservation Law (Pending + Held + Released + Rejected)",
      conservationBalancedTag: "Matches Physical Delivery",
      conservationMismatchTag: "Must Equal Physically Delivered",
      od01CapLabel: "Approved PO Release Cap",
      excessDeliveryLabel: "Excess delivery",
      od01CapExceededTag: "Exceeds approved PO cap — hold excess or amend PO first",
      presetReleaseWithinCap: "Release Within PO Cap",
      presetHoldAll: "Hold All",
      presetRejectAll: "Reject Unvalued",
      pendingQtyLabel: "Pending Check",
      heldQtyLabel: "Dock Held",
      releasedQtyLabel: "Released for Stock Acceptance",
      rejectedQtyLabel: "Rejected Unvalued",
      inspectionNotesLabel: "Dock Inspection Notes",
      inspectionNotesPlaceholder: "e.g. 4 PCS crushed box rejected; 20 PCS released for stock acceptance",
      evidenceRefLabel: "Inspection Evidence / Report Ref (Optional)",
      evidenceRefPlaceholder: "e.g. QC-MEMO-019",
      submitDockCheckButton: "Save Dock Inspection",
      submitDockCheckBusy: "Saving custody split...",
      dockCheckSuccessBanner: "Dock custody split and immutable audit trail updated with zero GL postings.",
      historyCardTitle: "Dock Inspection Audit Trail",
      emptyHistoryBody: "No subsequent dock checks have been recorded after initial arrival.",
      colCheckedAt: "Checked At (WIB)",
      colTransition: "Custody Transition",
      colSplitSnapshot: "Split Snapshot (Base)",
      colReasonAndActor: "Reason, Notes & Inspector",
      receiptStatusLabels: {
        ARRIVED: "Arrived at Dock",
        IN_DOCK_INSPECTION: "In Dock Inspection",
        RELEASED_FOR_ACCEPTANCE: "Released for stock acceptance",
        PARTIALLY_ACCEPTED: "Partially Accepted (Valued)",
        VALUED_ACCEPTED: "Valued & Accepted",
        FULLY_REJECTED_UNVALUED: "Fully Rejected (Unvalued)",
      },
      custodyStatusLabels: {
        ARRIVED: "Arrived at Dock",
        DOCK_CHECK_PENDING: "Pending Dock Check",
        DOCK_HELD: "Held at Dock",
        DOCK_REJECTED: "Rejected Unvalued",
        DOCK_RELEASED: "Released for stock acceptance",
      },
      discrepancyReasonLabels: {
        NONE: "No Discrepancy / Intact",
        DAMAGED_PACKAGING: "Damaged Packaging",
        WET_OR_DEFECTIVE_GOODS: "Wet or Defective Goods",
        OVERDELIVERY_OD01_HOLD: "Excess Delivery Held",
        WRONG_ITEM_OR_SPEC: "Wrong Item or Specification",
        MISSING_SUPPLIER_DOCS: "Missing Supplier Documents",
      },
      defaultReceivingStation: "Main Dock",
      hashPrefix: "Snapshot:",
      remainingCapPrefix: "Remaining cap",
      capPrefix: "Cap",
      discrepancyNotesLabel: "Discrepancy / Packaging Notes (Optional)",
      conditionEvidenceLabel: "Condition Evidence Ref (Optional)",
      splitCodes: {
        delivered: "Deliv",
        pending: "Pend",
        held: "Hold",
        released: "Rel",
        rejected: "Rej",
      },
      stockStatusLabels: {
        UNRESTRICTED: "Unrestricted Available",
        QUALITY_INSPECTION: "Quality Inspection Hold",
        BLOCKED: "Blocked Inventory",
      },
      gate2: {
        sectionTitle: "Stock Acceptance — Moving-Average Valuation & GRNI",
        od04Notice:
          "Stock acceptance posts Dr Inventory Asset / Cr GRNI in one transaction and recalculates entity moving-average cost with decimal precision.",
        readOnlyPermissionNote:
          "Your role grants do not include receiving.accept in this legal entity; valuation preview remains read-only.",
        acceptanceDateLabel: "Valued Posting Date",
        stockStatusLabel: "Destination Stock Status",
        notesLabel: "Valued Acceptance Notes (Optional)",
        notesPlaceholder: "e.g. Batch 2 accepted into main stockroom",
        colItem: "Line & Item (Base UoM)",
        colReleasedRemaining: "Remaining Released",
        colAcceptQty: "Accept Quantity (Base)",
        previewButton: "Calculate Valuation & GL Preview",
        previewBusy: "Calculating preview...",
        confirmButton: "Confirm Valued Acceptance",
        confirmBusy: "Posting Stock & GRNI...",
        previewStaleNotice:
          "Inputs changed after preview calculation. Recalculate preview before confirming.",
        previewCardTitle: "Moving-Average Recalculation & Balanced GL Preview",
        colPrevCost: "Before Qty / MAC",
        colProjectedCost: "Projected Qty / MAC",
        colAcceptedAmt: "Accepted Value (IDR)",
        journalPreviewTitle: "Balanced Journal Preview (Dr / Cr)",
        sideLabels: {
          DEBIT: "Debit",
          CREDIT: "Credit",
        },
        blockedHeading: "Posting Blocked (Valuation Rules / Period / Custody)",
        successPrefix: "Valued acceptance committed permanently:",
        replaySuffix: "(Repeat submission without duplicate stock or journal postings.)",
        openInventoryLink: "Inspect in Inventory & Valuation",
        linkedSectionTitle: "Stock Acceptances on This GRN",
        emptyLinked: "No stock acceptances posted for this receipt yet.",
        colAcceptanceRef: "Acceptance Ref & Date",
        colLinkedRefs: "Movement, GRNI & GL Journal",
        colAcceptedTotal: "Accepted Qty & Amount (IDR)",
        gate1GlBadgePrefix: "Dock receipt journal:",
        glBadgePrefix: "Stock acceptance journal:",
        locationLabel: "Destination Storage Location (Optional)",
        locationAutoOption: "Default Zone for Stock Status",
        lotNumberLabel: "Lot / Batch Number",
        lotNumberPlaceholder: "e.g., LOT-JKT-2611-01",
        lotRequiredBadge: "Lot Required",
        lotDisabledNote: "Lot tracking disabled",
        expiryDateLabel: "Expiry Date (Optional)",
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
        foreign_or_missing_purchase_order: "Purchase order was not found inside this legal entity.",
        po_not_eligible_for_receiving: "Purchase order is not open with an approved revision for receiving.",
        duplicate_supplier_delivery_note:
          "This supplier delivery note (Surat Jalan) is already recorded in this entity.",
        po_line_not_in_current_approved_revision:
          "A submitted line does not belong to the PO's current approved revision.",
        unsupported_uom_conversion: "No active UoM conversion exists between the received unit and base unit.",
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
          "GRNI Clearing (2110) GL account mapping is missing in Finance configuration.",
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
        location_not_found: "Warehouse location was not found in this legal entity.",
        location_inactive: "Selected warehouse location is inactive.",
      },
    },
    inventory: {
      pageTitle: "Inventory, Moving-Average Valuation & Open GRNI",
      backToOverview: "Entity Overview",
      loadErrorTitle: "Unable to load entity inventory ledger",
      retryButton: "Reload Inventory Ledger",
      od04PolicyBanner:
        "Valuation rules: per-entity moving-average valuation in functional currency (IDR); Quality Inspection and Blocked buckets retain carrying value while keeping zero fulfillment availability.",
      od10PolicyBanner:
        "Stock rules: negative stock and over-reservation are strictly blocked; intra-warehouse transfers and quality dispositions conserve stock and carrying value without extra journals.",
      tabListLabel: "Inventory module views",
      tabs: {
        positions: "Stock & Moving-Average Valuation",
        inspections: "Quality Inspections",
        accruals: "Open GRNI Accruals",
        movements: "Recent Stock Movements",
      },
      stats: {
        stockedItemsWithBalance: "Stocked Items in Pool",
        carryingValueTotal: "Total Carrying Value",
        openGrniTotal: "Open GRNI Liability",
        restrictedItemCount: "Items with Restricted Stock",
      },
      filterSearchLabel: "Search SKU, GRNI reference, or PO",
      filterSearchPlaceholder: "Filter SKU, GRNI ref, or PO...",
      filterStatusLabel: "Filter by stock bucket",
      allStockStatuses: "All Stock Buckets",
      refreshButton: "Refresh",
      positionsCardTitle: "Perpetual Stock Balances & Moving-Average Cost Pools",
      emptyPositionsTitle: "No Valued Inventory Balances Yet",
      emptyPositionsBody:
        "Confirm a valued stock acceptance in Receiving to initialize stock positions and moving-average valuation pools.",
      colItem: "Item Code & Name",
      colBuckets: "Stock Status & Available",
      colValuedQty: "Total Valued Qty",
      colMovingAverageCost: "Moving-Avg Cost & Carrying Value",
      colPoolStatus: "Pool Status",
      colAction: "Ledger",
      inspectLedgerButton: "Inspect Ledger",
      activeLedgerButton: "Ledger Open",
      bucketCodes: {
        unrestricted: "Unrest.",
        qi: "QI",
        blocked: "Blocked",
        available: "Avail.",
      },
      poolStatusLabels: {
        ACTIVE: "Pool Active",
        BLOCKED: "Blocked by valuation rules",
      },
      stockStatusLabels: {
        UNRESTRICTED: "Unrestricted",
        QUALITY_INSPECTION: "Quality Inspection",
        BLOCKED: "Blocked",
      },
      accrualStatusLabels: {
        OPEN: "Open (Unbilled)",
        PARTIALLY_CLEARED: "Partially Cleared",
        CLEARED: "Cleared",
      },
      movementTypeLabels: {
        PURCHASE_RECEIPT_ACCEPTANCE: "Purchase Stock Acceptance",
        LOCATION_TRANSFER: "Warehouse Location Transfer",
        QUALITY_STATUS_CHANGE: "Quality Status / Hold Transition",
        OPERATIONAL_ISSUE: "Operational Stock Issue",
        PURCHASE_RETURN_OUTBOUND: "Purchase Return Outbound",
      },
      entryTypeLabels: {
        RECEIPT_ACCEPTANCE: "Valued Acceptance",
        OPERATIONAL_ISSUE: "Operational Stock Issue",
        INVOICE_PRICE_ADJUSTMENT: "Invoice Price Adjustment",
      },
      accrualsCardTitle: "GRNI Accrual Subledger (Pending Three-Way Match)",
      emptyAccrualsTitle: "No GRNI Accruals Yet",
      emptyAccrualsBody:
        "Open GRNI accrual records appear when valued stock acceptances post.",
      colAccrualRef: "GRNI Ref & Date",
      colSourceChain: "Source Chain (Acceptance / GRN / PO / GL)",
      colSupplier: "Supplier",
      colOpenVsAccrued: "Remaining Open & Accrued",
      colAccrualStatus: "Accrual Status",
      movementsCardTitle: "Stock Movement History",
      emptyMovementsTitle: "No Stock Movements Recorded",
      emptyMovementsBody: "No inventory stock movements exist in this legal entity yet.",
      colMovementRef: "Movement Ref & Date",
      colMovementType: "Type & Source Document",
      colMovementQtyVal: "Quantity & Valuation (IDR)",
      colMovementActor: "Posted By",
      ledgerCardTitle: "Item Moving-Average Valuation Ledger",
      loadingLedger: "Loading valuation ledger...",
      selectItemPrompt: "Select any item row above to inspect sequential moving-average recalculations and linked GL journals.",
      emptyLedgerEntries: "No valuation ledger entries exist for this item yet.",
      colLedgerSeq: "Seq",
      colLedgerSource: "Date, Source & GL Journal",
      colLedgerDelta: "Qty Delta · Unit Cost · Value",
      colLedgerBeforeAfterCost: "Before → After MAC",
      colLedgerCarrying: "Ending Qty & Carrying",
      openReceivingLink: "Open Dock Receiving",
      zoneTypeLabels: {
        RECEIVING_STAGING: "Receiving Staging",
        STORAGE: "Storage Rack",
        QUARANTINE: "Quality Quarantine",
        BLOCKED_HOLD: "Blocked Hold Area",
        DISPATCH: "Dispatch Staging",
      },
      lotPolicyLabels: {
        NONE: "No Lot Tracking",
        OPTIONAL: "Optional Lot",
        REQUIRED: "Required Lot",
      },
      inspectionStatusLabels: {
        PENDING: "Pending Inspection",
        PARTIALLY_DECIDED: "Partially Decided",
        COMPLETED: "Completed",
      },
      reservationStatusLabels: {
        ACTIVE: "Active",
        PARTIALLY_CONSUMED: "Partially Consumed",
        FULFILLED: "Fulfilled",
        RELEASED: "Released",
      },
      reservationSourceLabels: {
        SALES_ORDER: "Sales Order",
        MANUAL_HOLD: "Manual Hold",
        FULFILLMENT: "Fulfillment Allocation",
      },
      qualityReasonLabels: {
        PASSED_SPECIFICATION: "Passed Specification Check",
        DAMAGED_OR_CONTAMINATED: "Damaged or Contaminated",
        SPEC_DEVIATION_HOLD: "Specification Deviation Hold",
        MISSING_CERTIFICATE: "Missing Certificate / COA",
        SUPERVISOR_REEVALUATION: "Supervisor Re-Evaluation",
      },
      inspectionsTab: {
        cardTitle: "Receipt Quality Inspection Queue (Quarantine)",
        emptyTitle: "No Quality Inspections Queued",
        emptyBody: "Stock acceptances posted into Quality Inspection appear here automatically for release or block disposition.",
        colInspectionRef: "Inspection Ref & Source",
        colSourceLot: "Item, Quarantine Zone & Lot",
        colQuantities: "Quantity Breakdown (Pending / Released / Blocked)",
        colStatusAction: "Status & Follow-Up",
        openItemButton: "Open Stock Detail & Dispose",
        releasedPrefix: "Released",
        blockedPrefix: "Blocked",
        pendingPrefix: "Pending",
      },
      detailSheet: {
        sectionTitle: "Stock Availability, Locations, Lots & Operations",
        loadingDetail: "Loading location balances, lots, inspections, and reservations...",
        selectPrompt: "Select any item row above to inspect locations, lots, quality dispositions, and stock reservations.",
        reconciledBadge: "Reconciled",
        unreconciledBadge: "Reconciliation Attention Needed",
        lotPolicyPrefix: "Lot Policy",
        metricTotalValued: "Total Valued On-Hand",
        metricUnrestricted: "Unrestricted",
        metricQualityInspection: "Quarantined (QI)",
        metricBlocked: "Blocked",
        metricReserved: "Reserved",
        metricAvailable: "Fulfillment Available",
        subTabOperations: "Locations, Lots & Operations",
        subTabTimeline: "State & Movement Timeline",
        balancesTitle: "Balances by Location, Lot & Status",
        emptyBalances: "No location balance rows recorded for this item yet.",
        colLocationZone: "Warehouse & Location (Zone)",
        colLotExpiry: "Lot Number & Expiry",
        colStockStatus: "Stock Status",
        colOnHandReservedAvailable: "On-Hand · Reserved · Available",
        operationsTitle: "Inventory & Quality Operations",
        qualityReadOnlyNotice:
          "Quality read-only mode: you can manage warehouse operations but do not have quality-inspection rights, keeping release and hold actions locked.",
        warehouseManageReadOnlyNotice:
          "Read-only mode: you do not have inventory-management rights in this entity to transfer stock, reserve inventory, or create locations.",
        dispositionCardTitle: "Record Quality Inspection Disposition",
        inspectionSelectLabel: "Queued Inspection Record",
        releaseQtyLabel: "Release Qty to Unrestricted",
        releaseLocationLabel: "Release Storage Location",
        blockQtyLabel: "Block Qty",
        blockLocationLabel: "Blocked Hold Location",
        reasonCodeLabel: "Quality Reason Code",
        evidenceRefLabel: "COA / Evidence Ref (Optional)",
        notesLabel: "Disposition / Movement Notes (Optional)",
        submitDispositionBusy: "Recording Disposition...",
        submitDispositionButton: "Record Quality Disposition",
        dispositionSuccessPrefix: "Quality disposition recorded via movement",
        invalidDispositionQtyError: "Enter a non-negative release and/or block quantity greater than zero.",
        invalidPositiveQtyError: "Enter a positive quantity greater than zero.",
        noPendingInspections: "No pending quarantine inspections exist on this item.",
        transferCardTitle: "Intra-Warehouse Location Transfer (Carrying Value Preserved)",
        sourceBalanceLabel: "Source Location Balance",
        emptyMovableBalancesOption: "No stocked location balances available",
        targetLocationLabel: "Target Location (Same Warehouse)",
        emptyTransferTargetOption: "No compatible target location in warehouse",
        transferQtyLabel: "Transfer Quantity",
        postingDateLabel: "Posting Date",
        submitTransferBusy: "Transferring Stock...",
        submitTransferButton: "Transfer Location",
        transferSuccessPrefix: "Stock transferred via movement",
        statusTransitionCardTitle: "Manual Stock Hold / Unblock (Quality)",
        fromStatusLabel: "From Status",
        toStatusLabel: "To Status",
        fromLocationLabel: "Source Location",
        toLocationLabel: "Target Location",
        statusQtyLabel: "Transition Quantity",
        submitStatusBusy: "Applying Status Change...",
        submitStatusButton: "Apply Status Transition",
        statusSuccessPrefix: "Stock status updated via movement",
        reservationCardTitle: "Create Explicit Stock Reservation",
        resLocationLabel: "Unrestricted Location",
        emptyReserveBalanceOption: "No unrestricted stock available to reserve",
        resLotLabel: "Lot (If Applicable)",
        resSourceTypeLabel: "Source Type",
        resSourceDocLabel: "Source Document Ref",
        resQtyLabel: "Reserve Quantity",
        resNotesLabel: "Reservation Notes (Optional)",
        submitReserveBusy: "Reserving Stock...",
        submitReserveButton: "Commit Stock Reservation",
        reserveSuccessPrefix: "Reservation created:",
        reservationsTableTitle: "Active Reservations & Release History",
        emptyReservations: "No reservations recorded for this item yet.",
        releaseQtyPlaceholder: "Blank = full remaining",
        releaseButton: "Release Qty",
        releaseAllButton: "Release All",
        releaseBusy: "Releasing...",
        colResRef: "Reservation Ref & Date",
        colResSource: "Source & Location / Lot",
        colResQty: "Reserved · Released · Remaining",
        colResStatus: "Status & Actions",
        warehouseToggleLabel: "Manage Warehouses & Storage Locations",
        warehouseCodeLabel: "Warehouse Code",
        warehouseNameLabel: "Warehouse Name",
        createWarehouseButton: "Add Warehouse",
        warehouseSelectLabel: "Warehouse",
        locationCodeLabel: "Location Code",
        locationNameLabel: "Location Name",
        zoneTypeLabel: "Location Zone",
        defaultReceivingLabel: "Default receiving zone",
        createLocationButton: "Save New Location",
        createBusy: "Saving...",
        warehouseCreatedMsg: "Created warehouse:",
        locationCreatedMsg: "Created warehouse location:",
        timelineTitle: "Location, Quality & Valuation Timeline",
        emptyTimeline: "No stock movement lines recorded for this item yet.",
        colTimelineRef: "Movement Ref & Date",
        colTimelineLocationLot: "Location, Zone & Lot",
        colTimelineDelta: "Status & Quantity Delta",
        colTimelineCost: "Unit Cost · Valuation Delta",
        issueCardTitle: "Operational Stock Issue (Dr 5100 COGS / Cr 1300 Inventory)",
        issueHint:
          "Issue unreserved unrestricted stock at current entity moving-average unit cost.",
        issueSourceLabel: "Issue Reference",
        issueLocationLabel: "Location & Lot Balance",
        issueQtyLabel: "Issue Quantity",
        issueNotesLabel: "Issue Notes",
        issueSubmitButton: "Post Operational Issue",
        issueSubmitBusy: "Posting issue...",
        issueSuccessPrefix: "Operational issue posted:",
        issueLotSelectLabel: "Lot",
        noLotOption: "No Lot",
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
        duplicate_warehouse_code: "Warehouse code already exists in this legal entity.",
        duplicate_location_code: "Location code already exists in this legal entity.",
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
      pageTitle: "Accounts Payable, Three-Way Match & Price Difference",
      backToOverview: "Entity Overview",
      loadErrorTitle: "Unable to load entity Accounts Payable workspace",
      retryButton: "Reload AP Data",
      accessDeniedTitle: "Accounts Payable Access Denied",
      accessDeniedBody:
        "Your access in this legal entity does not include reading or managing supplier bills.",
      readOnlyBanner:
        "Read-only mode: you can view supplier bills but cannot edit, approve variances, or post to the ledger.",
      od03GovernanceTitle: "Active Three-Way Match & Bill Type Policy",
      od03GovernanceBody:
        "Automatic price, quantity, and balance-difference tolerances are zero (exact match). Quantity overbilling and header balance differences block posting; price differences require independent approval and are apportioned over remaining stock coverage (1300 Inventory) and purchase price variance (5200).",
      od08GovernanceBody:
        "Only PO-backed supplier bills are active. Non-PO expense and supplier advance bills are blocked until the policy is approved.",
      od07TaxDisclaimer:
        "Indonesian PPN Input & PPh 23 tax rules are configurable; ensure Faktur Pajak and counterparty NPWP are verified before filing.",
      tabListLabel: "Accounts Payable views",
      tabs: {
        bills: "Supplier Bills",
        grniQueue: "Open GRNI Queue",
        subledger: "AP Subledger & Journals",
        policyTax: "Match & Tax Policy",
      },
      stats: {
        openPayableLiability: "Open AP Liability",
        openGrniPool: "Unbilled GRNI Pool",
        pendingApprovalBills: "Pending 4-Eyes Approval",
        blockedPayables: "Payment-Blocked Items",
      },
      refreshButton: "Refresh",
      newBillButton: "New Supplier Bill",
      filterSearchLabel: "Search bill, vendor invoice, PO, or supplier",
      filterSearchPlaceholder: "Search BILL / INV / PO / Supplier...",
      billsCardTitle: "Supplier Bills & Three-Way Match Register",
      emptyBillsTitle: "No Supplier Bills Recorded",
      emptyBillsBody:
        "Create a supplier bill draft from the Open GRNI Queue tab to match PO commitment, valued receipt, and vendor invoice.",
      grniQueueCardTitle: "Open GRNI Accrual Lines Eligible for Billing (PO Three-Way Match)",
      emptyGrniTitle: "All GRNI Accruals Billed",
      emptyGrniBody:
        "No unbilled accepted GRNI accrual lines remain in this legal entity.",
      subledgerCardTitle: "Accounts Payable Subledger & Valuation Revaluations",
      emptyPayablesTitle: "No Open Payable Items Yet",
      emptyPayablesBody: "AP subledger liabilities appear when an approved supplier bill is posted.",
      priceAdjustmentsTitle: "Invoice Price Adjustments & Stock-Coverage Apportionment",
      emptyPriceAdjustments: "No invoice price adjustments have posted in this entity yet.",
      policySectionTitle: "Active Three-Way Match Policy",
      exactMatchPolicyLabel: "Exact three-way match",
      taxTableTitle: "Active Supplier Tax Codes",
      createBillAction: "Bill This Receipt",
      composer: {
        titleNew: "Draft & Preview Supplier Bill (Three-Way Match)",
        titleEditPrefix: "Edit Supplier Bill Draft",
        cancelButton: "Close Composer",
        poSelectLabel: "Purchase Order (PO) & Supplier",
        emptyPoOption: "Select PO with open GRNI...",
        accrualLineSelectLabel: "GRNI Acceptance Line",
        emptyAccrualOption: "Select open GRNI line...",
        billTypeLabel: "Bill Scope",
        vendorInvoiceLabel: "Vendor Invoice Number",
        taxInvoiceLabel: "Tax Invoice / Faktur Pajak (Optional)",
        withholdingSlipLabel: "Bukti Potong PPh Ref (Optional)",
        invoiceDateLabel: "Invoice Date",
        dueDateLabel: "Due Date",
        postingDateLabel: "GL Preview Posting Date",
        declaredGrossLabel: "Vendor Declared Gross Amount (IDR)",
        syncComputedGrossButton: "Sync Computed Gross",
        billedQtyLabel: "Billed Qty (Base)",
        invoiceUnitPriceLabel: "Invoice Unit Price (IDR)",
        ppnCodeLabel: "Input VAT (PPN)",
        pphCodeLabel: "Withholding (PPh 23)",
        noneOption: "No Withholding",
        selectOptionPlaceholder: "Select tax code...",
        notesLabel: "Bill Notes",
        previewButton: "Run Live 3-Way Match Preview",
        previewBusy: "Computing match...",
        saveDraftButton: "Save Supplier Bill Draft",
        updateDraftButton: "Update Supplier Bill Draft",
        saveBusy: "Saving...",
        previewTitle: "Three-Way Match Preview & Stock-Coverage Split",
        comparisonTitle: "Line Comparison: PO · Open GRNI · Vendor Invoice",
        colOrderedAcceptedOpen: "PO · Open GRNI · Pool Stock",
        colBilledPrice: "Billed Qty & Price",
        colVarianceSplit: "Variance & 1300/5200 Split",
        colTaxes: "PPN / PPh 23 Taxes",
        journalPreviewTitle: "GL Posting Preview",
        colJournalSide: "Side",
        colJournalAccount: "GL Account",
        colJournalAmount: "Amount (IDR)",
        sideDebit: "Debit",
        sideCredit: "Credit",
        coveredStockLabel: "Covered Stock Share (To Inventory 1300)",
        uncoveredPpvLabel: "Uncovered Issued Share (To PPV 5200)",
        projectedCostLabel: "Projected New Moving Avg",
        bdDiffLabel: "Balance Diff (BD)",
        netApLabel: "Net AP Payable (2100)",
        stalePreviewNotice: "Inputs changed. Run preview again before saving or posting.",
      },
      detail: {
        sectionTitle: "Supplier Bill Detail, Audit Evaluations & AP Controls",
        closeButton: "Close Detail",
        headerRef: "Bill & Type",
        headerVendor: "Supplier & Schedule",
        headerDates: "Invoice / Due Date",
        headerMatchStatus: "3-Way Match Status",
        headerPaymentBlock: "Payment Block Status",
        headerTotals: "Financial Totals (IDR)",
        colAction: "Action",
        openDetailButton: "Open Detail",
        activeDetailButton: "Detail Open",
        colLineVarianceOutcome: "Price Diff & Match Outcomes",
        editDraftButton: "Edit Draft",
        blockingReasonsTitle: "Three-Way Match Blocking Reasons",
        linesTitle: "Billed Lines & Match Dimension Outcomes",
        adjustmentsTitle: "Stock Coverage Split & Pool Revaluations",
        taxesTitle: "Tax Determinations",
        evaluationsTitle: "Three-Way Match Evaluation Audit Trail",
        submitButton: "Submit for 4-Eyes Approval",
        submitBusy: "Submitting...",
        approveButton: "Approve Bill",
        rejectButton: "Reject to Draft",
        decideBusy: "Recording decision...",
        approveVarianceCheckbox: "Confirm four-eyes approval of unit price variance (PP) against GRNI acceptance cost",
        applyBlockCheckbox: "Place payment hold on posting (PAYMENT_BLOCKED)",
        decisionReasonLabel: "Approval Decision Reason",
        decisionReasonPlaceholder: "e.g. Price increase verified against supplier addendum",
        blockReasonLabel: "Payment Block Reason",
        sodSelfApprovalNotice:
          "Segregation of duties: the bill submitter cannot approve or reject their own submission.",
        postSectionTitle: "AP, Inventory & GL Posting",
        postingDateLabel: "GL Posting Date",
        postButton: "Review Bill Posting",
        postConfirmButton: "Post Permanently",
        postCancelButton: "Cancel",
        postWarning: "Posting records this bill in payables and the general ledger and may adjust inventory value. Once posted, the bill cannot be edited.",
        postBusy: "Posting...",
        blockControlTitle: "Payable Payment Hold / Release Control",
        holdPaymentButton: "Hold Payment",
        releasePaymentButton: "Release Payment Block",
        blockBusy: "Updating...",
        blockActionReasonLabel: "Hold / Release Reason",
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
        unbilledGrniShort: "Unbilled GRNI",
        poolOnHandShort: "Pool On-Hand",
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
        DRAFT_PREVIEW: "Draft Preview",
        SUBMIT: "Submit",
        POST_COMMIT: "GL Post",
      },
      billStatusLabels: {
        DRAFT: "Draft",
        PENDING_APPROVAL: "Pending Approval",
        APPROVED: "Approved (Ready to Post)",
        POSTED: "Posted",
        CANCELLED: "Cancelled",
      },
      matchStatusLabels: {
        MATCHED: "Exact Match",
        WITHIN_TOLERANCE: "Within Tolerance",
        APPROVAL_REQUIRED: "Approval Required",
        POSTING_BLOCKED: "Posting Blocked",
      },
      dimensionOutcomeLabels: {
        MATCHED: "Matched",
        WITHIN_TOLERANCE: "Within Tolerance",
        VARIANCE_APPROVAL_REQUIRED: "Approval Required",
        BLOCKED: "Blocked",
      },
      paymentBlockLabels: {
        NONE: "Payable / Clear",
        PAYMENT_BLOCKED: "Payment Blocked",
        RELEASED: "Released",
      },
      payableStatusLabels: {
        OPEN: "Open",
        PARTIALLY_PAID: "Partially Paid",
        PAID: "Paid",
        REVERSED: "Reversed",
      },
      taxRoleLabels: {
        PPN_INPUT: "PPN Input",
        PPH_WITHHOLDING: "PPh Withholding",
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
          "Billed quantity exceeds remaining unbilled accepted GRNI capacity (DQ = 0).",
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
      pageTitle: "Supplier Returns, Replacements & Credits",
      lead: "Handle unvalued dock rejections, valued unbilled returns, and post-bill supplier returns under independent approval control and supplier return and tax rules.",
      backToOverview: "Back to Overview",
      loadErrorTitle: "Failed to Load Supplier Returns Module",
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
      colMatrixCase: "Return Case",
      colMatrixResolution: "Resolution",
      colMatrixPrecondition: "Precondition",
      colMatrixEffect: "Stock, GRNI & GL Effect",
      colMatrixDisposition: "Disposition",
      stats: {
        pendingApprovalCount: "Pending Approval",
        openReplacementCount: "Open Replacements (RPA)",
        unbilledGrniReversedTotal: "Unbilled GRNI Reversed",
        supplierCreditNotesTotal: "AP Supplier Credits",
      },
      tabListLabel: "Supplier returns ledger views",
      tabs: {
        queued: "Queued Return Sources",
        returns: "Return Authorizations (SRN)",
        replacements: "Replacements (RPA)",
        credits: "Supplier Credit Notes (SCN)",
      },
      subQueues: {
        m1Unvalued: "Unvalued Dock Rejections",
        m2Unbilled: "Valued Unbilled Receipts (GRNI)",
        m3Billed: "Posted AP Invoices",
      },
      prepareReturnButton: "Prepare Return",
      receiveReplacementButton: "Receive Replacement",
      openDetailButton: "Open Detail",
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
        apDeltaShort: "AP Delta",
        billShort: "Bill",
        payableShort: "Payable",
        baseShort: "Base",
        grniShort: "GRNI",
        poolShort: "Pool",
        grniOpenShort: "GRNI Open",
        dockCustodyLabel: "Dock Custody",
      },
      matrixRulesByCode: {
        M1: {
          label: "Rejected at dock",
          resolution: "Replacement Only (RPA) / Close Without Replacement",
          precondition: "Rejected at the dock inspection (unvalued custody)",
          effect: "Zero GL, Inventory, or GRNI entries; optional RPA replacement (commercial bill delta Rp 0)",
        },
        M2: {
          label: "Unbilled stock return",
          resolution: "Close Without Replacement / Replacement Only (RPA)",
          precondition: "Open unbilled GRNI, unreserved unrestricted/blocked stock, open period, four-eyes approved",
          effect: "Stock outbound Credit 1300 (MAC), Debit 2110 GRNI +/- 5200 PPV, plus optional RPA",
        },
        M3: {
          label: "Supplier credit note",
          resolution: "AP Supplier Credit Note (SCN)",
          precondition: "Unpaid POSTED bill, zero WHT, Nota Retur if vatable, four-eyes AP approval verified",
          effect: "Credit 1300 Inventory + SCN Credit + Debit 2100 AP + Credit 1410 VAT +/- 5200 PPV",
        },
        M4: {
          label: "Replacement after billing",
          resolution: "Replacement Only (RPA)",
          precondition: "Return references an already POSTED supplier bill",
          effect: "Blocked by the return policy; a supplier credit note is required instead",
        },
        M5: {
          label: "Paid or partly paid bill",
          resolution: "AP Supplier Credit Note (SCN)",
          precondition: "Referenced supplier bill already has partial or full settlement",
          effect: "Blocked because the bill is paid or partly paid; a separate cash-refund settlement is required",
        },
        M6: {
          label: "Bill with withholding tax",
          resolution: "AP Supplier Credit Note (SCN)",
          precondition: "Referenced supplier bill line carries PPh withholding tax",
          effect: "Blocked under the tax rules until a withholding reversal procedure is defined",
        },
        M7: {
          label: "Closed or locked period",
          resolution: "Any Mode (Valued Return)",
          precondition: "Target posting fiscal period is CLOSED or LOCKED",
          effect: "Posting requires an open period. Choose a posting date in an open period.",
        },
      },
      paidAmountShort: "Paid",
      emptyUnvaluedTitle: "No Open Unvalued Dock Rejections",
      emptyUnvaluedBody: "Dock-rejected units with remaining unreturned capacity appear here.",
      emptyUnbilledTitle: "No Open Valued Unbilled GRNI Lines",
      emptyUnbilledBody: "Valued stock acceptances with remaining unbilled balance and returnable stock appear here.",
      emptyBilledTitle: "No Posted Billed Invoice Lines",
      emptyBilledBody: "Posted AP supplier invoice lines eligible for credit notes or blocked because they are paid or carry withholding appear here.",
      emptyReturnsTitle: "No Supplier Return Authorizations Yet",
      emptyReturnsBody: "Select a queued source line above to compose a supplier return.",
      emptyReplacementsTitle: "No Replacement Authorizations (RPA) Issued",
      emptyReplacementsBody: "RPAs issue automatically when returns execute with replacement-only resolution.",
      emptyCreditsTitle: "No Supplier Credit Notes (SCN) Posted",
      emptyCreditsBody: "SCN-YYYY-NNNNN credit note records post when AP credit note returns execute.",
      colSourceDoc: "Source Document",
      colItemAndPo: "Item & PO",
      colQtyEligible: "Qty & Eligible Remaining",
      colUnitCostPrice: "Unit Cost / Price",
      colMatrixState: "Return eligibility",
      colAction: "Action",
      colReturnNumber: "Return Ref & Date",
      colCaseAndMode: "Case & Resolution Mode",
      colAmounts: "Valuation Impact (Inv / GRNI / Credit)",
      colStatus: "Status & Actors",
      colRpaNumber: "RPA Number & Return",
      colRpaEntitlement: "Replacement Entitlement",
      colRpaCost: "Authorized Unit Cost",
      colCreditNumber: "Credit Note & Bill",
      colNotaRetur: "Tax Nota Retur",
      colCreditBreakdown: "Credit Breakdown (Base / PPN / Total / PPV)",
      colPostedRefs: "GL Journal & Stock Movement",
      composer: {
        title: "Supplier Return Composer & Live Impact Preview",
        closeButton: "Close Composer",
        sourceSummaryLabel: "Selected Source",
        caseTypeLabel: "Return Case Type",
        resolutionModeLabel: "Resolution Mode",
        returnDateLabel: "Return Date",
        reasonCodeLabel: "Return Reason",
        carrierRefLabel: "Carrier / Dispatch Tracking Ref",
        carrierRefPlaceholder: "e.g. TRK-JKT-001",
        taxReturnNoteLabel: "Tax Return Note Number / Nota Retur",
        taxReturnNotePlaceholder: "e.g. NR-2026-0001",
        taxReturnNoteHint: "Mandatory for billed returns subject to PPN.",
        notesLabel: "Return Notes",
        notesPlaceholder: "Inspection remarks or dispatch instructions",
        lineQtyLabel: "Return Quantity (Base UoM)",
        stockLocationLabel: "Source Stock Location & Status",
        noLocationNeeded: "Physical dock custody rejection — does not deduct valued book inventory.",
        lineNotesLabel: "Line Notes",
        previewButton: "Preview GL & Policy Impact",
        previewBusy: "Evaluating Preview...",
        saveDraftButton: "Save Return Draft",
        saveDraftBusy: "Saving Draft...",
        updateDraftButton: "Update Draft",
        previewTitle: "Matrix Evaluation & Live GL Journal Preview",
        previewBlockedLabel: "Policy Blocked",
        previewSupportedLabel: "Eligible / Supported",
        previewBlockedGlNotice:
          "Journal entry preview is suppressed while return policy or tax rules block this scenario.",
        previewZeroGlNotice:
          "No journal entries to preview for this combination.",
        previewPeriodOpen: "Fiscal Period Open",
        previewPeriodClosed: "Fiscal Period Closed",
        previewInventoryCredit: "Inventory Credit (1300)",
        previewGrniReversal: "GRNI Reversal (2110)",
        previewCreditSubtotal: "Credit Subtotal (Base)",
        previewPpnReversal: "PPN Input Reversal (1410)",
        previewCreditTotal: "Total Credit Note (Dr 2100)",
        previewPpvDifference: "MAC Variance / PPV (5200)",
        journalPreviewTitle: "Balanced GL Entry Preview",
        colDebit: "Debit",
        colCredit: "Credit",
      },
      replacementModal: {
        title: "Receive Replacement Against RPA Entitlement",
        subtitle: "Record the arrival of replacement goods within the remaining RPA quota. When stock is accepted, the approved unit cost is used.",
        remainingEntitlementLabel: "Remaining Open Replacement Entitlement",
        commercialPriceNote: "Commercial Incremental Unit Price: Rp 0 (Replacement — no second supplier invoice)",
        authorizedCostLabel: "Authorized Inventory Unit Cost",
        receivedQtyLabel: "Delivered Quantity (Base UoM)",
        receivedDateLabel: "Arrival Date",
        deliveryNoteLabel: "Replacement Delivery Note Number",
        deliveryNotePlaceholder: "e.g. SJ-RPA-2026-01",
        stationLabel: "Receiving Station",
        stationPlaceholder: "Dock A — Replacement",
        vehicleRefLabel: "Vehicle / Seal Ref (Optional)",
        notesLabel: "Arrival Notes (Optional)",
        flagInspectionLabel: "Flag replacement arrival for dock quality inspection",
        submitButton: "Record Replacement Arrival (GRN)",
        submitBusy: "Recording Replacement...",
        cancelButton: "Cancel",
      },
      detail: {
        selectPromptTitle: "Select a Supplier Return Authorization",
        selectPromptBody:
          "Click any SRN row under Return Authorizations or save a new draft to inspect lineage, independent approval, and execution.",
        closeSheet: "Close Sheet",
        headerReturnNumber: "Return Ref & Draft",
        headerSourceChain: "Originating Document Chain",
        headerSupplier: "Supplier & Nota Retur",
        headerCaseResolution: "Case & Resolution Mode",
        lineageTitle: "Linked Downstream & Upstream References",
        linesTitle: "Return Lines & Source Stock Allocation",
        colItem: "Item",
        colQty: "Return Qty",
        colInvGrni: "Inventory / GRNI Effect",
        colCreditPpnPpv: "AP Credit / PPN / PPV",
        colSourceBucket: "Source Location & Status",
        taxDeterminationsTitle: "Indonesian Tax Reversal Determinations",
        taxBaseLabel: "Reversal Taxable Base",
        taxAmountLabel: "PPN Input Reversal (1410)",
        creditNoteSummaryTitle: "Recorded AP Supplier Credit Note",
        replacementLinksTitle: "Issued Replacement Authorizations (RPA)",
        livePreviewTitle: "Execution Impact Preview",
        submitButton: "Submit for Approval",
        submitBusy: "Submitting...",
        decisionTitle: "Independent Approval Decision",
        decisionReasonLabel: "Approval / Rejection Reason",
        approveButton: "Approve Return",
        rejectButton: "Reject / Return to Draft",
        decisionBusy: "Recording Decision...",
        sodHint: "Segregation of duties: the submitter cannot approve or reject their own return submission.",
        executeTitle: "Execute Return Across Stock, GRNI, Credit Note & GL",
        postingDateLabel: "Execution / GL Posting Date",
        executeButton: "Execute Supplier Return",
        executeBusy: "Executing...",
        noPermManageHint:
          "Requires receiving, inventory, or supplier-bill management rights in this legal entity to submit.",
        noPermApproveHint:
          "Requires independent approval authority to decide.",
        noPermExecuteHint:
          "Requires execution rights in this legal entity to accept stock, manage inventory, or post bills.",
        defaultApproveReason: "Return verified and approved against supporting documents",
        defaultRejectReason: "Returned to draft for quantity or Nota Retur correction",
      },
      caseTypeLabels: {
        UNVALUED_DOCK_REJECTION: "Rejected at dock",
        VALUED_UNBILLED_RETURN: "Unbilled stock return",
        VALUED_BILLED_RETURN: "Billed stock return",
        "VALUED_*": "Valued Returns",
      },
      resolutionModeLabels: {
        CLOSE_WITHOUT_REPLACEMENT: "Close Without Replacement",
        REPLACEMENT_ONLY: "Replacement Only (RPA)",
        AP_CREDIT_NOTE: "AP Supplier Credit Note (SCN)",
      },
      statusLabels: {
        DRAFT: "Draft",
        PENDING_APPROVAL: "Pending Approval",
        APPROVED: "Approved (Ready to Execute)",
        EXECUTED: "Executed",
        CANCELLED: "Cancelled",
      },
      dispositionLabels: {
        SUPPORTED: "Supported",
        BLOCKED_POLICY_OD05: "Blocked by return policy",
        BLOCKED_POLICY_OD07: "Blocked by tax rules",
        BLOCKED_CLOSED_PERIOD: "Period Closed",
      },
      rpaStatusLabels: {
        ACTIVE: "Open (Awaiting Replacement)",
        PARTIALLY_RECEIVED: "Partially Received",
        FULFILLED: "Fulfilled",
        CANCELLED: "Cancelled",
      },
      reasonCodeLabels: {
        DAMAGED_OR_DEFECTIVE: "Damaged or Defective",
        WRONG_ITEM_OR_SPEC: "Wrong Item or Specification",
        OVERDELIVERY_RETURN: "Overdelivery Return",
        EXPIRED_OR_SHORT_SHELF_LIFE: "Expired or Short Shelf Life",
        COMMERCIAL_AGREEMENT_RETURN: "Commercial Agreement Return",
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
      pageTitle: "Supplier Payments, Outbound Clearing & Bank Reconciliation",
      lead: "Two-stage AP settlement: draft proposals & simulated payment files (0 GL/AP effect), four-eyes release into Outbound Clearing 1120 (Dr 2100 / Cr 1120), and bank statement matching to Cash & Bank 1110.",
      backToOverview: "Back to Overview",
      openPayablesLink: "Open AP Ledger",
      loadErrorTitle: "Failed to load payments and banking ledger",
      retryButton: "Retry Loading",
      refreshButton: "Refresh",
      readOnlyBanner: "Read-only mode: your entity role permits inspecting payments and bank reconciliation, but proposals, releases, imports, and matches require active AP/Finance permissions.",
      od06PolicyBanner: "Simulated payment instruction files never initiate transfers or post to the ledger or payables; release into Outbound Clearing requires independent authorization and an explicit release reference.",
      policyToggleShow: "Show Clearing Controls",
      policyToggleHide: "Hide Controls",
      policyStagesTitle: "Two-Stage Settlement & Outbound Clearing (1120) Lifecycle",
      statsAriaLabel: "Settlement and bank clearing summary",
      preparedByPrefix: "Prepared:",
      releasedByPrefix: "Released:",
      clearingOpenShort: "1120 Open:",
      settledShort: "Settled:",
      paidShort: "Paid:",
      openShort: "Open:",
      glCashPrefix: "GL Cash:",
      glClearingPrefix: "Clearing:",
      statusActiveLabel: "Active",
      statusInactiveLabel: "Inactive",
      stageCards: {
        stage1Title: "1. Proposal & Simulated File",
        stage1Body: "Allocate open payables and preview CSV instruction (0 GL, AP open).",
        stage2Title: "2. Independent Release",
        stage2Body: "Independent approver + release reference posts Dr 2100 AP / Cr 1120 Outbound Clearing.",
        stage3Title: "3. Bank Statement Match",
        stage3Body: "Reconcile debit bank statement lines (Dr 1120 Clearing / Cr 1110 Cash) once per transaction.",
        stage4Title: "4. Reject & Reversal Control",
        stage4Body: "Unreconciled bank rejections reverse cleanly via linked journal, reopening supplier payables.",
      },
      stats: {
        openPayablesTotal: "Open Eligible Payables",
        pendingReleaseTotal: "Simulated / Pending Release (0 GL)",
        outboundClearingOpen: "Open Outbound Clearing 1120",
        reconciledBankTotal: "Reconciled Bank Outflows 1110",
      },
      proofReconciled: "1120 Clearing Reconciled (GL = Subledger)",
      proofMismatch: "1120 Clearing Variance Detected",
      tabListLabel: "Supplier settlement and bank views",
      tabs: {
        payments: "Payment Proposals & Clearing (PAY)",
        reconciliation: "Bank Statements & Matching (BST / BMK)",
        accounts: "Bank Accounts & 1120 Proof",
      },
      composer: {
        toggleOpen: "Prepare Payment Proposal",
        toggleClose: "Close Composer",
        title: "Supplier Payment Proposal Composer (0 GL While Draft)",
        bankAccountLabel: "Source Operating Bank Account",
        payableLabel: "Open Eligible AP Payable",
        allocatedAmountLabel: "Allocated Amount (IDR)",
        beneficiaryBankLabel: "Beneficiary Bank Name",
        beneficiaryAccountLabel: "Beneficiary Account Number",
        beneficiaryHolderLabel: "Beneficiary Account Holder",
        paymentMethodLabel: "Payment Method",
        paymentDateLabel: "Payment Date",
        notesLabel: "Remittance / Payment Notes",
        previewTitle: "Pre-Release Summary Confirmation",
        previewSimulationWarning: "Saving this proposal reserves open allocation capacity only — AP balances and GL remain untouched until four-eyes release.",
        submitCreate: "Save Payment Proposal",
        creating: "Saving proposal...",
        noOpenPayables: "No unblocked open payables remain in this entity.",
        noActiveBankAccounts: "No active bank account configured.",
      },
      tables: {
        paymentsTitle: "Supplier Payments & Clearing Batches",
        emptyPayments: "No supplier payment proposals or clearing batches recorded yet.",
        colPaymentRef: "Reference & Simulated File",
        colSupplierBank: "Supplier & Beneficiary",
        colStageAmount: "Amount & Open Clearing 1120",
        colClearingJournal: "Status & GL Journal",
        colActions: "Action",
        openDetailCta: "Inspect / Act",
        openPayablesTitle: "Eligible Open Accounts Payable",
        emptyOpenPayables: "No open payables currently due.",
        colPayable: "Payable & Supplier",
        colInvoiceDue: "Invoice & Due Date",
        colBalance: "Remaining Open / Paid",
        statementsTitle: "Imported Bank Statements",
        emptyStatements: "No bank statements imported yet.",
        colStatement: "Statement & Reference",
        colBankTotals: "Account · Debit Total",
        statementLinesTitle: "Bank Statement Lines (Reconciliation Staging)",
        emptyStatementLines: "No bank statement lines staged yet.",
        colLineRef: "Bank Reference & Description",
        colDirectionAmt: "Direction & Unmatched",
        colMatchStatus: "Match Status",
        colReconcileAction: "Match",
        matchesTitle: "Posted Bank Payment Matches (BMK)",
        emptyMatches: "No bank reconciliation matches posted yet.",
        colMatchNo: "Match No & Posting Date",
        colMatchedDocs: "Payment & Statement Line",
        colMatchGl: "Clearing Journal & Amount",
        colReverseAction: "Reversal",
        bankAccountsTitle: "Entity Bank Master Accounts",
        emptyBankAccounts: "No bank accounts configured.",
      },
      statementImport: {
        toggleOpen: "Import CSV Statement",
        toggleClose: "Close Import Form",
        title: "Import CSV Bank Statement (Fingerprint Deduplication)",
        bankAccountLabel: "Target Bank Account",
        statementRefLabel: "Bank Statement Reference",
        statementDateLabel: "Statement Date",
        openingBalLabel: "Opening Balance (IDR)",
        closingBalLabel: "Closing Balance (IDR)",
        csvLabel: "CSV Rows (ValueDate,Direction,Amount,BankReference,Counterparty,Description)",
        csvHelper: "Each line is fingerprinted so a duplicate statement import cannot double-settle payments.",
        importCta: "Import Bank Statement",
        importing: "Importing...",
      },
      reconcilePanel: {
        matchAction: "Reconcile Line",
        targetPaymentLabel: "Released Payment in Outbound Clearing 1120",
        postingDateLabel: "GL Posting Date (1120 -> 1110)",
        matchAmountLabel: "Amount to Reconcile (IDR)",
        confirmMatch: "Confirm & Post Dr 1120 / Cr 1110",
        matching: "Reconciling...",
        cancelMatch: "Cancel",
        noEligiblePayments: "No Released / Partially Reconciled payments remain on this bank account.",
        reverseCta: "Reverse Match",
        reversing: "Reversing...",
        reverseReasonLabel: "Reversal Reason",
        defaultReverseReason: "Bank statement matching correction",
      },
      bankConfig: {
        title: "Configure Operating Bank Account",
        accountCodeLabel: "Account Code",
        bankNameLabel: "Bank Name",
        branchNameLabel: "Branch",
        accountNumberLabel: "Bank Account Number",
        holderNameLabel: "Account Holder",
        glCashLabel: "Cash & Bank GL Account (1110)",
        glClearingLabel: "Outbound Clearing GL Account (1120)",
        saveCta: "Save Bank Account",
        saving: "Saving...",
        clearingProofTitle: "Live Outbound Clearing 1120 Proof (GL vs Subledger)",
        glClearingBalance: "GL Account 1120 Net Credit Balance",
        subledgerClearingBalance: "Sum of Unreconciled Released Payments",
        discrepancyLabel: "Variance (GL vs Subledger)",
        glCashBalance: "Cash & Bank 1110 Net Balance",
      },
      detail: {
        sheetLabel: "Supplier Payment Clearing Detail",
        closeLabel: "Close payment detail sheet",
        headerPayment: "Payment & Originators",
        headerBankBeneficiary: "Bank Account & Beneficiary",
        headerAmounts: "Total & Open Clearing",
        stageBannerSimulated: "Stage 1/2: File simulation performs zero fund transfers and zero GL/AP posting until four-eyes release.",
        stageBannerReleased: "Stage 3 (Outbound Clearing Open): Dr 2100 / Cr 1120 posted; awaiting bank statement match.",
        stageBannerReconciled: "Stage 4 (Settled): Outbound Clearing 1120 cleared cleanly into Cash & Bank 1110.",
        stageBannerRejected: "Bank Rejected: Linked compensating journal Dr 1120 / Cr 2100 restored open supplier payables.",
        allocationsTitle: "Payable Invoice Allocations",
        colPayableNo: "Payable No",
        colInvoiceNo: "Supplier Invoice",
        colBefore: "Open Before",
        colAllocated: "Allocated",
        colAfter: "Remaining After",
        instructionsTitle: "Simulated Payment Instruction Snapshots (Non-Live · 0 GL)",
        noInstructions: "No simulated instruction file generated yet.",
        simulateFileBtn: "Generate Simulated File (0 GL)",
        simulatingFile: "Simulating...",
        simulationWarningBadge: "SIMULATED FILE · ZERO LIVE BANK TRANSFER",
        submitBtn: "Submit for Four-Eyes Release",
        submitting: "Submitting...",
        releaseTitle: "Authorize Independent Payment Release",
        releaseRefLabel: "Portal / Bank Release Reference",
        postingDateLabel: "Release GL Posting Date",
        releaseBtn: "Release & Post Dr 2100 / Cr 1120",
        releasing: "Releasing...",
        sodHint: "Segregation of duties: the payment preparer and submitter cannot release their own proposal.",
        noReleasePermHint: "Payments can only be released by a different user with approval or posting authority.",
        rejectTitle: "Record Bank Rejection (Reverse Dr 1120 / Cr 2100)",
        rejectReasonLabel: "Bank Rejection Reason",
        rejectBtn: "Record Bank Rejection & Restore AP",
        rejecting: "Reversing...",
        defaultRejectReason: "Clearing bank rejected: invalid beneficiary account details",
        matchesSectionTitle: "Linked Bank Statement Reconciliations (BMK)",
        journalLabel: "Release Journal (1120)",
        reversalJournalLabel: "Reversal Journal",
      },
      statusLabels: {
        DRAFT: "Draft Proposal",
        PENDING_RELEASE: "Pending Release (0 GL)",
        RELEASED: "Released to Clearing (1120)",
        PARTIALLY_RECONCILED: "Partially Reconciled",
        RECONCILED: "Bank Reconciled",
        BANK_REJECTED: "Bank Rejected (Reversed)",
        CANCELLED: "Cancelled",
      },
      statementLineStatusLabels: {
        UNMATCHED: "Unmatched",
        PARTIALLY_MATCHED: "Partially Matched",
        MATCHED: "Matched",
        IGNORED: "Ignored",
      },
      matchStatusLabels: {
        POSTED: "Posted (1120 -> 1110)",
        REVERSED: "Reversed",
      },
      methodLabels: {
        BANK_TRANSFER_IDR: "Bank Transfer (IDR)",
        CLEARING_RTGS: "SKN / RTGS Clearing",
        BIFAST_IDR: "BI-FAST (IDR)",
      },
      errors: {
        four_eyes_violation:
          "Segregation of duties forbids releasing your own prepared or submitted payment.",
        release_reference_required:
          "An explicit bank or portal release reference is required before posting to Outbound Clearing.",
        payable_payment_blocked:
          "Selected supplier payable currently holds an active PAYMENT_BLOCKED lock.",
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
      pageTitle: "Customer Sales Orders & Commercial Commitments",
      lead: "Create and approve customer orders with live inventory availability checks, effective-dated Output VAT, independent authorization, and immutable revision snapshots.",
      backToOverview: "Back to Overview",
      refreshButton: "Refresh",
      readOnlyBanner:
        "Read-only mode: your account can inspect sales commitments in this legal entity, while drafting or approving requires active sales permissions.",
      od09PolicyBanner:
        "Order pricing rules: positive unit prices and quantities with discounts locked at zero; no automated credit-limit overrides; sales order numbering commits strictly after independent approval.",
      policyToggleShow: "Show Order Pricing Rules",
      policyToggleHide: "Hide Rules",
      statsAriaLabel: "Sales order commitment and queue summary metrics",
      policyCards: {
        rule1Title: "1. Customer & Item Eligibility",
        rule1Body: "Requires ACTIVE customer eligibility on entity plus sales-allowed catalogue items and exact decimal UoM conversion.",
        rule2Title: "2. Order Pricing Rules",
        rule2Body: "Quantities and unit prices must be positive. Discounts and automatic credit-limit overrides are not available.",
        rule3Title: "3. Stock Visibility & Output Tax",
        rule3Body: "Reads live inventory availability without reserving stock and evaluates effective-dated output tax rules.",
        rule4Title: "4. Locked Revisions & Fulfillment Guard",
        rule4Body: "Approval freezes the revision snapshot permanently; later amendments or cancellations cannot reduce reserved or dispatched quantities.",
      },
      stats: {
        approvedTotalValue: "Approved Commitments",
        pendingApprovalCount: "Four-Eyes Queue",
        approvedCount: "Committed Sales Orders",
        totalOrderedBaseQty: "Total Ordered Base Units",
      },
      tabListLabel: "Sales orders panel navigation",
      tabs: {
        orders: "Sales Orders Ledger",
        editor: "Order & Revision Editor",
        queue: "Four-Eyes Approval Queue",
      },
      composer: {
        newDraftCta: "New Sales Order",
        titleCreate: "Create New Sales Order Draft (Rev 1)",
        titleEditDraft: "Edit Draft Sales Order",
        titleEditAmendment: "Edit Amendment Revision Draft",
        customerLabel: "Customer (Active Entity)",
        orderDateLabel: "Order Date",
        requestedDateLabel: "Requested Delivery Date",
        termsDaysLabel: "Payment Terms (Days)",
        customerRefLabel: "Customer PO Reference",
        customerRefPlaceholder: "PO-CUST-2026-001",
        deliveryAddressLabel: "Customer Delivery Address",
        deliveryAddressPlaceholder: "Jl. Raya Industri Jababeka Block C-12, Bekasi",
        changeReasonLabel: "Revision Change Reason",
        changeReasonPlaceholder: "e.g., Adjusted requested delivery schedule and line 1 quantity",
        notesLabel: "Commercial Notes",
        notesPlaceholder: "Delivery instructions or commercial notes",
        od09BannerNote: "Order pricing rules active: discounts locked at Rp 0; automated credit-limit overrides disabled.",
        linesTitle: "Order Lines, Stock Availability & Output Tax",
        addLineBtn: "Add Line Item",
        removeLineBtn: "Remove",
        colItem: "Sales Item",
        colUom: "UoM",
        colQty: "Quantity",
        colPrice: "Unit Price (IDR)",
        colTax: "Output Tax",
        colTotal: "Subtotal + Tax",
        colStockAvail: "Stock (Base)",
        stockAvailBadge: "Avail",
        stockOnHandPrefix: "On-Hand:",
        stockAvailablePrefix: "Avail:",
        noTaxOption: "Tax Exempt / 0%",
        subtotalLabel: "Taxable Subtotal",
        taxTotalLabel: "Total Output VAT",
        grandTotalLabel: "Order Commitment Total",
        totalBaseQtyLabel: "Total Base Quantity",
        saveDraftCta: "Save Order Draft",
        saving: "Saving...",
        resetEditorBtn: "Cancel / Reset Editor",
        noEligibleMaster: "No eligible active customers or sales items configured on this entity.",
      },
      tables: {
        ordersTitle: "Entity Sales Orders Ledger",
        emptyOrders: "No sales orders match the current filter.",
        searchPlaceholder: "Search SO number, draft, reference, or customer...",
        statusFilterAll: "All Statuses",
        colOrderDoc: "SO / Draft Number & Date",
        colCustomerRef: "Customer & Delivery Address",
        colDatesTerms: "Delivery & Terms",
        colRevisionAmount: "Revision & Total Value",
        colStatus: "Status & Fulfillment",
        colAction: "Action",
        detailCta: "Details & Revisions",
        queueTitle: "Independent Approval Queue",
        emptyQueue: "No sales order revisions are currently awaiting approval.",
        submittedByPrefix: "Submitted:",
        revPrefix: "Rev",
        baseQtyShort: "Base:",
        taxPrefix: "VAT:",
        openRevTag: "Open Revision",
      },
      detail: {
        titlePrefix: "Sales Order Detail",
        closeLabel: "Close detail panel",
        headerCustomer: "Customer & Delivery Address",
        headerScheduleTerms: "Schedule, Reference & Terms",
        headerAmounts: "Value Summary & Snapshot Hash",
        refPrefix: "Cust PO:",
        termsSuffix: "days",
        requestedPrefix: "Requested:",
        subtotalPrefix: "Subtotal:",
        taxPrefix: "Output VAT:",
        hashLabel: "Snapshot SHA-256",
        linesTitle: "Revision Items & Output Tax",
        colLineItem: "Item & Description",
        colLineQtyBase: "Qty & Base Conversion",
        colLinePriceTax: "Unit Price & Tax",
        colLineTotal: "Line Total",
        diffTitle: "Revision Diff vs Baseline",
        diffHeaderTitle: "Commercial Header Changes",
        diffNoHeaderChanges: "No commercial header field changes.",
        diffGrandTotalDelta: "Grand Total Delta",
        diffBaseQtyDelta: "Base Qty Delta",
        approvalBannerDraft: "Draft revision: mutable and without committed SO number; edit or submit for four-eyes approval.",
        approvalBannerPending: "Pending independent approval: the order is locked and cannot be edited.",
        sodHint: "Independent approval rule: the revision creator or submitter cannot approve or reject their own submission.",
        noApprovePermHint: "Requires independent sales-approval authority to decide this revision.",
        decisionReasonLabel: "Approval / Rejection Decision Reason",
        decisionReasonPlaceholder: "Record commercial verification notes or requested corrections",
        approveCta: "Approve & Commit SO",
        rejectCta: "Reject Revision",
        deciding: "Recording Decision...",
        submitCta: "Submit for Four-Eyes Approval",
        submitting: "Submitting...",
        editDraftCta: "Edit This Draft Revision",
        amendTitle: "Create New Amendment Revision (Rev +1)",
        amendReasonLabel: "Commercial Amendment Reason",
        amendReasonPlaceholder: "e.g., Delivery address change or quantity increase",
        amendCta: "Create Amendment Draft",
        amending: "Creating Amendment...",
        closeOrCancelTitle: "Short-Close or Cancel Order",
        closeOrCancelReasonLabel: "Official Close / Cancellation Reason",
        closeOrCancelReasonPlaceholder: "Record reason for short-closing or cancelling order",
        closeCta: "Short-Close Order",
        cancelCta: "Cancel Order",
        processingAction: "Processing...",
        revisionHistoryTitle: "Inspect Frozen / Active Revision",
        selectRevLabel: "Displayed revision",
        approvedByPrefix: "Decided:",
        diffFieldNames: {
          customer: "Customer",
          orderDate: "Order Date",
          requestedDeliveryDate: "Requested Delivery",
          deliveryAddress: "Delivery Address",
          paymentTermsDays: "Terms (Days)",
          customerReference: "Customer Ref",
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
        PENDING_APPROVAL: "Pending Approval",
        APPROVED: "Approved (Committed)",
        CLOSED: "Closed",
        CANCELLED: "Cancelled",
      },
      revisionStatusLabels: {
        DRAFT: "Draft",
        PENDING_APPROVAL: "Pending Approval",
        APPROVED: "Approved",
        REJECTED: "Rejected",
        SUPERSEDED: "Superseded",
        CANCELLED: "Cancelled",
      },
      fulfillmentLabels: {
        NOT_APPLICABLE: "Not Active",
        NOT_FULFILLED: "Unfulfilled",
        PARTIALLY_RESERVED: "Partially Reserved",
        FULLY_RESERVED: "Fully Reserved",
        PARTIALLY_DISPATCHED: "Partially Dispatched",
        FULLY_DISPATCHED: "Fully Dispatched",
        SHORT_CLOSED: "Short-Closed",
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
          "This revision snapshot is frozen and can no longer be changed.",
        duplicate_so_number:
          "This sales order number is already assigned in this legal entity.",
        insufficient_entity_permission:
          "Your active role grants do not permit performing this sales order action.",
      },
    },
    fulfillment: {
      heading: "Sales Fulfillment, Stock Reservation, Pick & Dispatch",
      lead:
        "Allocate unrestricted stock against approved sales orders, confirm warehouse picks (PCK), and dispatch shipments (SHP) with weighted-average cost-of-goods journals.",
      backToEntityLink: "Back to Overview",
      refreshButton: "Refresh",
      refreshing: "Refreshing...",
      loading: "Loading sales fulfillment queue, location reservations, and shipments...",
      accessDeniedHeading: "Fulfillment & Dispatch Access Denied",
      accessDeniedBody:
        "Your account does not hold active inventory or sales permissions for this legal entity.",
      readOnlyBanner:
        "Read-only mode: you can inspect fulfillment progress and shipments in this entity, but reserving, picking, and dispatching require inventory-management rights.",
      od10PolicyBanner:
        "Only unrestricted stock in storage and dispatch zones can be reserved or shipped; dispatch deducts inventory and posts Dr 5100 COGS / Cr 1300 Inventory Asset in one transaction.",
      policyToggleShow: "View Stock Reservation Rules",
      policyToggleHide: "Hide Rules",
      policyCards: {
        rule1Title: "1. No Restricted or Negative Stock",
        rule1Body:
          "Quarantined (QUALITY_INSPECTION), blocked (BLOCKED), or expired lot balances have zero fulfillment availability and are rejected deterministically.",
        rule2Title: "2. Stock Reservations",
        rule2Body:
          "Total reservations cannot exceed the location available balance or the unfulfilled order quantity; stock already reserved for another order cannot be allocated again.",
        rule3Title: "3. Partial Dispatch & Moving-Average COGS",
        rule3Body:
          "Dispatch consumes the reservation, reduces on-hand and reserved balances in lockstep, records MOV movement, and posts balanced GL Dr 5100 COGS / Cr 1300 Inventory Asset.",
        rule4Title: "4. Commitment Guard & Delivery Evidence",
        rule4Body:
          "Sales orders with active reservations or partial dispatches cannot be cancelled; delivery confirmation records recipient and signed POD reference.",
      },
      statsAriaLabel: "Sales fulfillment summary metrics",
      stats: {
        openOrderRemainingBaseQty: "Remaining Undispatched SO Units",
        activeReservedBaseQty: "Active Reserved Units (RSV)",
        pickedReadyToDispatchBaseQty: "Picked Ready to Dispatch (PCK)",
        totalDispatchedCogsAmount: "Total Dispatched COGS (5100)",
      },
      tabListLabel: "Fulfillment and dispatch workbench tabs",
      tabs: {
        orders: "SO Fulfillment Queue",
        reservationsAndPicks: "Reservations & Warehouse Picks",
        shipments: "Shipments, COGS & POD",
      },
      ordersPanel: {
        title: "Approved Sales Orders & Unrestricted Location Allocation",
        empty: "No approved sales orders exist on this legal entity yet.",
        colSoCustomer: "SO Number & Customer",
        colLineItem: "Line Item & Lot Policy",
        colProgressQty: "Ordered · Reserved · Dispatched",
        colAvailBins: "Eligible Unrestricted Locations & Lots",
        colAction: "Action",
        orderedPrefix: "Ordered:",
        reservedPrefix: "Reserved:",
        dispatchedPrefix: "Dispatched:",
        remainingReservePrefix: "Unallocated:",
        avgCostPrefix: "Avg Cost:",
        availPrefix: "Avail:",
        lotPrefix: "Lot:",
        lotPolicyLabels: {
          NONE: "No Lot Tracking",
          OPTIONAL: "Optional Lot",
          REQUIRED: "Lot Required",
        },
        noEligibleBins: "No UNRESTRICTED balance available",
        reserveBtn: "Reserve Stock",
        drawerTitlePrefix: "Allocate Stock Reservation for",
        selectLocationLotLabel: "Select Unrestricted Location & Lot Balance",
        reserveQtyLabel: "Base Quantity to Reserve",
        notesLabel: "Warehouse Reservation Notes",
        notesPlaceholder: "First shipment allocation",
        submitReserveCta: "Confirm Stock Reservation (RSV)",
        reserving: "Reserving...",
        cancelDrawerBtn: "Cancel",
      },
      picksPanel: {
        reservationsTitle: "Active Sales Order Reservations (inventory.stock_reservations)",
        emptyReservations: "No sales order stock reservations exist on this entity yet.",
        colRsvDoc: "RSV Number & Status",
        colSoLineItem: "SO & Item",
        colLocLot: "Warehouse · Location · Lot",
        colReservedBalances: "Reserved · Consumed · Remaining",
        colAction: "Action",
        remainingPrefix: "Rem RSV:",
        inPickPrefix: "In Pick:",
        unallocPrefix: "Pickable:",
        releaseBtn: "Release RSV",
        releasing: "Releasing...",
        createPickQuickBtn: "Create & Confirm Pick (PCK)",
        creatingPick: "Creating Pick...",
        picksTitle: "Warehouse Pick Orders (fulfillment.pick_orders)",
        emptyPicks: "No warehouse pick orders exist on this entity yet.",
        colPickDoc: "Pick Number & Date",
        colSoWarehouse: "SO & Warehouse",
        colPickLines: "Location & Item Breakdown",
        colPickQty: "Requested · Picked · Dispatched",
        reqPrefix: "Req:",
        pickedPrefix: "Picked:",
        dispatchedPrefix: "Dispatched:",
        remPrefix: "Rem:",
        maxPrefix: "Max:",
        confirmPickBtn: "Confirm Pick",
        confirmingPick: "Confirming...",
        openDispatchDrawerBtn: "Dispatch Shipment (SHP)",
        dispatchDrawerTitlePrefix: "Dispatch Shipment & Post COGS from",
        dispatchDateLabel: "Dispatch Date",
        deliveryNoteLabel: "Delivery Note Reference (Surat Jalan)",
        deliveryNotePlaceholder: "e.g., SJ-JKT-2026-001",
        carrierNameLabel: "Carrier / Fleet Name",
        carrierNamePlaceholder: "e.g., Internal Fleet / JNE Trucking",
        vehicleLabel: "Vehicle / Tracking Number",
        vehiclePlaceholder: "e.g., B 9412 TCD",
        dispatchQtyLabel: "Base Quantity to Dispatch Now",
        projectedCogsPrefix: "Projected COGS Posting (Dr 5100 / Cr 1300):",
        submitDispatchCta: "Confirm Dispatch & Post COGS",
        dispatching: "Dispatching & Posting...",
      },
      shipmentsPanel: {
        title: "Outbound Sales Shipments, Stock Movements & COGS Ledger (fulfillment.shipments)",
        empty: "No sales shipments have been dispatched on this entity yet.",
        colShipmentDoc: "Shipment Number & Date",
        colCustomerDelivery: "Customer, Destination & Delivery Note",
        colItemsQty: "Items, Location & Dispatched Qty",
        colCogsLedger: "COGS Value & Ledger Links",
        colStatusEvidence: "Status & Delivery Evidence (POD)",
        colAction: "Action",
        sjPrefix: "Delivery Note:",
        movementPrefix: "Movement:",
        journalPrefix: "GL Journal:",
        podPrefix: "POD:",
        openDeliverDrawerBtn: "Confirm POD",
        deliverDrawerTitlePrefix: "Confirm Customer Delivery Evidence —",
        confirmedByLabel: "Recipient Name at Customer Site",
        confirmedByPlaceholder: "e.g., Tari Wibowo (Receiving Dock)",
        evidenceRefLabel: "Signed POD / Delivery Receipt Reference",
        evidenceRefPlaceholder: "e.g., POD-GRN-2026-001",
        submitDeliverCta: "Record Delivery Confirmation (DELIVERED)",
        confirmingDelivery: "Recording...",
      },
      statusLabels: {
        ACTIVE: "Active Reservation",
        PARTIALLY_CONSUMED: "Partially Consumed",
        FULFILLED: "Fulfilled",
        RELEASED: "Released",
        OPEN: "Open (Awaiting Pick)",
        PICKED: "Picked (Ready to Ship)",
        DISPATCHED: "Dispatched (In Transit)",
        DELIVERED: "Delivered (POD Confirmed)",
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
      heading: "Customer Billing, Output Tax & Accounts Receivable",
      lead:
        "Invoice eligible dispatched shipments (SHP), determine legal-entity output tax (PPN), post Dr 1200 AR / Cr 4100 Revenue + Cr 2210 Output VAT journals, and issue linked credit notes.",
      backToEntityLink: "Back to Overview",
      refreshButton: "Refresh",
      refreshing: "Refreshing...",
      loading: "Loading billable shipment capacity, customer invoices, and AR subledger...",
      accessDeniedHeading: "Billing & Receivables Access Denied",
      accessDeniedBody:
        "Your account does not hold active finance or sales permissions on this legal entity.",
      readOnlyBanner:
        "Read-only mode: you can inspect customer invoices and AR balances on this entity, but drafting or posting requires active sales/finance permissions.",
      od07PolicyBanner:
        "Billing is strictly backed by dispatched shipment capacity (SHP); output tax uses effective-dated entity rules with mandatory Faktur Pajak or SKB evidence; posted invoices are immutable (correct only via linked Credit Note).",
      policyToggleShow: "View Billing Rules",
      policyToggleHide: "Hide Rules",
      policyCards: {
        rule1Title: "1. Shipment-Backed Anti-Double-Billing",
        rule1Body:
          "Invoices may only bill remaining unbilled shipment quantities; each shipped quantity can be billed only once.",
        rule2Title: "2. Mandatory Output Tax Evidence",
        rule2Body:
          "Tax rates derive from entity OUTPUT tax rules (PPN-OUT-11 / PPN-OUT-EXEMPT); Faktur Pajak or SKB reference is required before posting with zero automated filing.",
        rule3Title: "3. AR + GL Posting",
        rule3Body:
          "Finalizing an invoice posts Dr 1200 AR / Cr 4100 Revenue (+ Cr 2210 Output VAT) and creates the source-linked AR receivable.",
        rule4Title: "4. Permanent Invoices & Compensating Credit Notes",
        rule4Body:
          "Posted invoices are permanent and cannot be changed or deleted; corrections must be issued as linked Credit Notes with Nota Retur evidence.",
      },
      statsAriaLabel: "Customer billing and receivables summary metrics",
      stats: {
        unbilledDispatchedQty: "Unbilled Dispatched Units",
        openDraftInvoicesCount: "Draft / Submitted Invoices",
        postedRevenueNetTotal: "Net Posted Revenue",
        openReceivablesTotal: "Open Receivables (AR)",
      },
      tabListLabel: "Customer billing and AR workbench tabs",
      tabs: {
        billable: "Billable Shipments (SHP)",
        invoices: "Invoices & Credit Notes",
        receivables: "AR Subledger",
      },
      billablePanel: {
        title: "Dispatched Shipment Lines with Remaining Billable Capacity",
        empty: "All shipments on this entity are fully billed or no outbound shipments exist yet.",
        colShipmentSo: "Shipment (SHP) & SO",
        colCustomerItem: "Customer & Item",
        colCapacity: "Shipped · Billed · Eligible",
        colUnitPrice: "Base Unit Price",
        colAction: "Action",
        shippedPrefix: "Shipped:",
        billedPrefix: "Billed:",
        eligiblePrefix: "Eligible:",
        draftInvoiceBtn: "Draft Invoice",
        drawerTitlePrefix: "Compose Customer Invoice Draft from",
        cancelBtn: "Cancel",
        invoiceDateLabel: "Invoice Date",
        dueDateLabel: "Due Date",
        taxCodeLabel: "Output Tax Code (OUTPUT)",
        evidenceRefLabel: "Faktur Pajak / SKB Evidence Ref (Optional on Draft)",
        evidenceRefPlaceholder: "e.g., FP-010.001-26.00000001",
        billQtyLabel: "Quantity to Bill",
        maxPrefix: "Max:",
        notesLabel: "Invoice Notes",
        notesPlaceholder: "Partial billing for first delivery",
        previewSubtotal: "Taxable Subtotal (DPP)",
        previewTax: "Output Tax",
        previewGrandTotal: "Invoice Total (AR)",
        submitDraftCta: "Save Invoice Draft",
        creatingDraft: "Saving Draft...",
      },
      invoicesPanel: {
        title: "Customer Invoices & Credit Notes Ledger (billing.customer_invoices)",
        empty: "No customer invoices or credit notes exist on this entity yet.",
        colDocType: "Document & Date",
        colCustomerSo: "Customer & SO",
        colTaxEvidence: "Tax Classification & Evidence",
        colAmounts: "DPP · Tax · Grand Total",
        colStatusLedger: "Status & GL Link",
        colAction: "Action",
        subtotalPrefix: "DPP:",
        taxPrefix: "Tax:",
        evidencePrefix: "Ref:",
        journalPrefix: "GL:",
        creditOfPrefix: "Credits:",
        submitBtn: "Submit to Finance",
        submitting: "Submitting...",
        cancelBtn: "Cancel",
        cancelling: "Cancelling...",
        postBtn: "Post AR & GL",
        creditBtn: "Credit Note",
        postDrawerTitlePrefix: "Confirm Irreversible Posting for",
        postWarningBanner:
          "This action is irreversible: the invoice will be permanently locked, a balanced GL journal (Dr 1200 / Cr 4100 + Cr 2210) will be posted, and an AR receivable will be created.",
        postEvidenceLabel: "Faktur Pajak / SKB Evidence Reference (Required)",
        postEvidencePlaceholder: "e.g., FP-010.001-26.00000001 or SKB-2026-01",
        postPreviewHeader: "GL Posting Preview",
        glPreviewDrAr: "Dr 1200 Accounts Receivable (AR Control)",
        glPreviewCrRevenue: "Cr 4100 Sales Revenue",
        glPreviewCrOutputVat: "Cr 2210 Output VAT Payable",
        confirmPostCta: "Finalize & Post Permanently",
        posting: "Posting AR & GL...",
        creditDrawerTitlePrefix: "Issue Compensating Credit Note for",
        creditDateLabel: "Credit Note Date",
        creditEvidenceLabel: "Nota Retur / Tax Evidence Reference (Required)",
        creditEvidencePlaceholder: "e.g., NR-2026-0001",
        creditQtyLabel: "Quantity to Credit",
        creditMaxPrefix: "Rem:",
        creditNotesLabel: "Correction / Return Reason",
        creditNotesPlaceholder: "Quantity or quality adjustment",
        confirmCreditCta: "Finalize & Post Credit Note",
        postingCredit: "Posting Credit Note...",
      },
      receivablesPanel: {
        title: "Customer Accounts Receivable Subledger (ar.customer_receivables)",
        empty: "No posted customer receivables exist on this entity yet.",
        colArDoc: "AR Number & Invoice",
        colCustomer: "Customer",
        colDates: "Invoice & Due Date",
        colOriginalCredited: "Original · Credited · Received",
        colOpenBalance: "Open AR Balance",
        colStatusGl: "Status & GL Journal",
        originalPrefix: "Orig:",
        creditedPrefix: "Credited:",
        receivedPrefix: "Paid:",
        duePrefix: "Due:",
      },
      docTypeLabels: {
        INVOICE: "Customer Invoice",
        CREDIT_NOTE: "Credit Note",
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
        CREDITED: "Fully Credited",
      },
      errors: {
        billing_exceeds_shipped_capacity:
          "Requested billing quantity exceeds remaining unbilled shipment (SHP) capacity.",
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
      heading: "Customer Receipts, Allocation & AR Aging",
      lead:
        "Import inbound bank statement CREDIT lines, confirm customer receipts (Dr 1110 Bank / Cr 1200 AR Control), allocate across one or multiple open invoices while tracking unapplied balances, and review GL-reconciled AR Aging.",
      backToEntityLink: "Back to Overview",
      refreshButton: "Refresh",
      refreshing: "Refreshing...",
      loading: "Loading inbound bank statement lines, customer receipts, and AR aging...",
      accessDeniedHeading: "Receivables & Aging Access Denied",
      accessDeniedBody:
        "Your account does not hold active finance or sales permissions on this legal entity.",
      readOnlyBanner:
        "Read-only mode: you can inspect customer receipts and receivables aging in this entity, but importing statements, confirming receipts, allocating, and reversing require journal-posting rights.",
      od09PolicyBanner:
        "Receipts require deduplicated inbound bank CREDIT lines; the sum of allocations cannot exceed receipt or open invoice balances; unapplied remainders stay explicitly tracked.",
      policyToggleShow: "View Receipt Allocation Rules",
      policyToggleHide: "Hide Rules",
      policyCards: {
        rule1Title: "1. Anti-Duplicate Inbound Bank Lines",
        rule1Body:
          "Every inbound CREDIT statement line is guarded by a digital fingerprint so one bank credit is never recognized twice.",
        rule2Title: "2. Amount Conservation & Unapplied Funds",
        rule2Body:
          "Allocations cannot exceed receipt amount or invoice open balance; any unallocated remainder is explicitly carried as Unapplied balance.",
        rule3Title: "3. GL 1200 Control Reconciliation",
        rule3Body:
          "GL 1200 AR Control always reconciles to Total Open Receivables minus Total Unapplied Customer Receipts.",
        rule4Title: "4. Compensating Reversal",
        rule4Body:
          "Reversing a receipt posts Dr 1200 / Cr 1110, restores allocated invoice open amounts, and unmatches the source bank statement line.",
      },
      statsAriaLabel: "Receivables and GL 1200 reconciliation summary metrics",
      stats: {
        totalOpenReceivables: "Total Open Receivables",
        totalUnappliedReceipts: "Unapplied Receipts",
        netArSubledger: "Net AR Subledger",
        glArControlBalance: "GL 1200 Control Balance",
        glReconciledBadge: "GL 1200 = AR Subledger",
        glVarianceBadge: "GL Control Variance",
      },
      tabListLabel: "Customer receipts and AR aging workbench tabs",
      tabs: {
        bankAndReceipts: "Inbound Bank (CREDIT)",
        allocations: "Receipts & Allocations",
        aging: "AR Aging",
      },
      bankPanel: {
        title: "Inbound Bank Statement Lines (Bank Credits)",
        empty: "No inbound CREDIT bank statement lines have been imported on this entity yet.",
        importCsvBtn: "Import Bank CSV",
        colDateRef: "Value Date & Bank Ref",
        colBankCounterparty: "Bank Account & Counterparty",
        colAmount: "Inbound Amount",
        colStatus: "Reconciliation Status",
        colAction: "Action",
        confirmReceiptBtn: "Confirm Receipt",
        importDrawerTitle: "Import Inbound Bank Statement (CSV · Deduplicated)",
        bankAccountLabel: "Entity Bank Account",
        stmtRefLabel: "Statement Reference",
        stmtDateLabel: "Statement Date",
        csvLabel: "CSV Rows (ValueDate,Direction,Amount,BankReference,Counterparty,Description)",
        submitImportCta: "Import Statement Lines",
        importing: "Importing...",
        cancelBtn: "Cancel",
        confirmDrawerTitlePrefix: "Confirm Customer Receipt & Initial Allocation —",
        customerLabel: "Identify Customer",
        receiptDateLabel: "Receipt Posting Date (GL)",
        notesLabel: "Receipt Notes",
        notesPlaceholder: "Customer transfer settlement",
        initialAllocHeader: "Initial Allocation to Open Invoices (Optional — remainder stays Unapplied)",
        receivedPrefix: "Received:",
        allocatedPrefix: "Allocated:",
        unappliedPrefix: "Unapplied:",
        openInvoicePrefix: "Open:",
        noOpenInvoicesForCustomer: "This customer currently has no open invoices — 100% of the receipt will be recorded as Unapplied balance.",
        confirmReceiptCta: "Confirm & Post Dr 1110 / Cr 1200",
        confirming: "Posting...",
      },
      receiptsPanel: {
        title: "Customer Receipts & Invoice Allocations Ledger",
        empty: "No confirmed customer receipts exist on this entity yet.",
        colReceiptDoc: "RCT Number & Date",
        colCustomerBank: "Customer & Bank Ref",
        colAmounts: "Received · Allocated · Unapplied",
        colAllocations: "Invoice Allocations",
        colStatusGl: "Status & GL Journal",
        colAction: "Action",
        receivedPrefix: "Rcvd:",
        allocatedPrefix: "Alloc:",
        unappliedPrefix: "Unapp:",
        bankRefPrefix: "Bank:",
        journalPrefix: "GL:",
        reversalJournalPrefix: "Rev:",
        allocateBtn: "Allocate",
        reverseBtn: "Reverse",
        allocateDrawerTitlePrefix: "Allocate Remaining Unapplied Funds for",
        noOpenInvoicesToAllocate: "No open invoices are currently available for this customer.",
        confirmAllocateCta: "Save Allocations",
        allocating: "Allocating...",
        reverseDrawerTitlePrefix: "Reverse Confirmed Customer Receipt",
        reverseDateLabel: "Reversal Date (GL)",
        reverseReasonLabel: "Reversal Reason (Required)",
        reverseReasonPlaceholder: "e.g., Bank recall / misidentified customer",
        confirmReverseCta: "Confirm Reversal (Dr 1200 / Cr 1110)",
        reversing: "Reversing...",
      },
      agingPanel: {
        title: "Customer Accounts Receivable Aging Schedule",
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
        totalRowLabel: "Entity Total",
      },
      bankStatusLabels: {
        UNMATCHED: "Unmatched",
        PARTIALLY_MATCHED: "Partially Matched",
        MATCHED: "Reconciled",
      },
      receiptStatusLabels: {
        CONFIRMED: "Received (Unapplied)",
        PARTIALLY_ALLOCATED: "Partially Allocated",
        ALLOCATED: "Fully Allocated",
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
      heading: "Accounting Reports, Control Reconciliations & Period Close",
      lead: "Trial Balance, Profit & Loss, Balance Sheet, 5-control GL-to-subledger reconciliations, source-linked drilldown, and audited period close governance.",
      backToEntity: "Back to Entity Overview",
      readOnlyNotice:
        "Read-only mode in active entity: you can inspect statements, drill into GL journals, and export CSV, while period close/lock/reopen actions require finance permissions.",
      governanceTitle: "Opening Balances & Period Reopen Policy (Pending Approval)",
      governanceBody:
        "Closing a period blocks new postings and records an immutable close-review snapshot. Reopening is permitted only from CLOSED with a mandatory written reason; LOCKED periods are permanently frozen.",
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
      periodLabel: "Reporting Period",
      refreshButton: "Refresh",
      exportCsvButton: "Export Trial Balance CSV",
      kpiTbBalanceLabel: "Trial Balance Debits / Credits",
      kpiTbBalancedBadge: "Balanced",
      kpiTbUnbalancedBadge: "Unbalanced",
      kpiNetIncomeLabel: "Period Net Income / (Loss)",
      kpiTotalAssetsLabel: "Total Assets (Balance Sheet)",
      kpiControlStatusLabel: "5 GL Control Accounts",
      kpiAllReconciled: "5/5 Reconciled",
      kpiVariancesFound: "Variance Detected",
      tabReconciliationClose: "Reconciliation & Close",
      tabTrialBalance: "Trial Balance",
      tabStatements: "P&L & Balance Sheet",
      tabAgingSummary: "AP & AR Aging Summary",
      reconciliationsTitle: "5-Control Account Reconciliations (GL vs Subledger)",
      reconciliationsSubtitle:
        "Compares posted General Ledger control balances against operational subledgers (Cash/Bank, AR, Inventory, GRNI, and AP).",
      colControlAccount: "Control Account",
      colGlBalance: "GL Balance",
      colSubledgerBalance: "Subledger Balance",
      colVariance: "Variance",
      colOpenItems: "Open Items",
      colStatus: "Status",
      colDrilldown: "Drilldown",
      drilldownButton: "Inspect GL",
      periodCloseTitle: "Financial Periods & Close Controls",
      periodCloseSubtitle:
        "Close a period to block further postings, permanently lock after review, or reopen a CLOSED period with written justification.",
      colPeriodCode: "Period",
      colDateRange: "Date Range",
      colPeriodStatus: "Status",
      colCloseNote: "Latest Note",
      colActions: "Actions",
      closePeriodButton: "Close Period",
      lockPeriodButton: "Lock Permanently",
      reopenPeriodButton: "Reopen",
      closeHistoryTitle: "Period Close Audit History",
      closeHistoryEmpty: "No period close or reopen reviews recorded yet in this entity.",
      colReviewTime: "Timestamp (WIB)",
      colReviewAction: "Action",
      colReviewTb: "Trial Balance Total",
      colReviewVariances: "Control Variances",
      colReviewReason: "Note / Reason",
      tbTitle: "Trial Balance",
      tbSubtitle: "Select any account row to drill down into the underlying posted GL journals.",
      colAccount: "Account",
      colType: "Type",
      colOpeningDr: "Opening (Dr)",
      colOpeningCr: "Opening (Cr)",
      colPeriodDr: "Period (Dr)",
      colPeriodCr: "Period (Cr)",
      colEndingDr: "Ending (Dr)",
      colEndingCr: "Ending (Cr)",
      tbTotalLabel: "Trial Balance Total",
      tbEmpty: "No active GL accounts found in this entity.",
      pnlTitle: "Profit & Loss Statement",
      pnlRevenueHeading: "Revenue",
      pnlExpenseHeading: "Cost of Goods Sold & Expenses",
      pnlTotalRevenue: "Total Revenue",
      pnlTotalExpense: "Total Expense",
      pnlNetIncome: "Net Income / (Loss)",
      bsTitle: "Balance Sheet",
      bsAssetHeading: "Assets",
      bsLiabilityHeading: "Liabilities",
      bsEquityHeading: "Equity",
      bsCurrentEarnings: "Current Year Earnings",
      bsTotalAssets: "Total Assets",
      bsTotalLiabEquity: "Total Liabilities & Equity",
      bsBalancedBadge: "Balanced",
      bsUnbalancedBadge: "Out of Balance",
      agingTitle: "AP & AR Aging Summary",
      agingSubtitle: "Open balance distribution by due-date bucket as of the selected period end date.",
      agingApHeading: "Accounts Payable (AP) Aging",
      agingArHeading: "Accounts Receivable (AR) Aging",
      agingCurrent: "Current",
      aging1To30: "1–30 Days",
      aging31To60: "31–60 Days",
      aging61To90: "61–90 Days",
      agingOver90: "> 90 Days",
      agingTotalOpen: "Total Open",
      agingOpenCountSuffix: "open items",
      drilldownTitle: "GL Account Ledger Drilldown",
      drilldownLoading: "Loading posted journal lines...",
      drilldownEmpty: "No posted journal entries found for this account in the selected range.",
      drilldownCloseButton: "Close Panel",
      colJournalNumber: "Journal #",
      colPostingDate: "Date",
      colSource: "Module / Source",
      colDescription: "Description",
      colDebit: "Debit",
      colCredit: "Credit",
      colRunningBalance: "Running Balance",
      drawerCloseTitle: "Close Financial Period",
      drawerLockTitle: "Permanently Lock Financial Period",
      drawerReopenTitle: "Reopen Closed Period",
      drawerNoteLabel: "Close Note (Optional)",
      drawerNotePlaceholder: "e.g. All 5 control accounts reconciled; ready for month-end close.",
      drawerReasonLabel: "Reopen Justification (Required)",
      drawerReasonPlaceholder: "e.g. Late month-end adjustment approved by Group Controller.",
      drawerSubmitClose: "Confirm Close Period",
      drawerSubmitLock: "Confirm Permanent Lock",
      drawerSubmitReopen: "Request reopen",
      drawerCancel: "Cancel",
      drawerBusy: "Processing...",
      successClosed: "Financial period closed and immutable close-review snapshot recorded.",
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
      kpiAriaLabel: "Accounting KPI Summary",
      sourceModuleLabels: {
        DEMO_SEED: "Opening Seed",
        MANUAL_GL: "Manual GL",
        GL_REVERSAL: "GL Reversal",
        GL_MANUAL: "Manual GL journal",
        INVENTORY: "Inventory",
        PROCUREMENT: "Procurement",
        AP: "Accounts Payable",
        PAYABLES: "Accounts Payable",
        CASH: "Cash & Bank",
        PAYMENTS: "Payments & Bank",
        FULFILLMENT: "Fulfillment",
        BILLING: "Billing",
        AR: "Accounts Receivable",
        RECEIVABLES: "Accounts Receivable",
      },
      sourceDocumentTypeLabels: {
        OPENING_SEED: "Opening Balance",
        MANUAL_JOURNAL: "Manual Journal",
        JOURNAL_ENTRY: "GL Journal Entry",
        JOURNAL_REVERSAL: "Reversal Entry",
        PURCHASE_ORDER: "Purchase Order (PO)",
        GOODS_RECEIPT: "Goods Receipt (GRN)",
        VALUED_ACCEPTANCE: "Valued Acceptance",
        SUPPLIER_INVOICE: "Supplier Invoice",
        SUPPLIER_BILL: "Supplier Bill (AP)",
        SUPPLIER_RETURN: "Supplier Return",
        SUPPLIER_CREDIT_NOTE: "Supplier Credit Note",
        SUPPLIER_PAYMENT: "Supplier Payment",
        BANK_PAYMENT_MATCH: "Bank Payment Match",
        BANK_PAYMENT_RECONCILIATION: "Bank Reconciliation",
        BANK_PAYMENT_REJECTION: "Bank Rejection",
        SALES_ORDER: "Sales Order (SO)",
        SALES_SHIPMENT: "Sales Dispatch",
        CUSTOMER_INVOICE: "Customer Invoice",
        CUSTOMER_CREDIT_NOTE: "Customer Credit Note",
        CUSTOMER_RECEIPT: "Customer Receipt",
        CUSTOMER_RECEIPT_REVERSAL: "Receipt Reversal",
        BUSINESS_DOCUMENT: "Business Document",
        FINANCIAL_PERIOD: "Financial Period",
        OUTBOX_MESSAGE: "Integration Outbox",
        BANK_STATEMENT: "Bank Statement",
        PICK_ORDER: "Pick Order",
        STOCK_RESERVATION: "Stock Reservation",
        STOCK_MOVEMENT: "Stock Movement",
        RECEIPT_INSPECTION: "Receipt Inspection",
        ITEM: "Catalog Item",
        PARTNER: "Business Partner",
        WAREHOUSE: "Warehouse",
        TAX_CODE: "Tax Code",
        GL_ACCOUNT: "GL Account",
        APPROVAL_CASE: "Approval Case",
        INVITATION: "User Invitation",
        ENTITY_ACCESS_GRANT: "Entity Access Grant",
        REPLACEMENT_AUTHORIZATION: "Replacement Authorization (RPA)",
        SUPPLIER_CREDIT: "Supplier Credit (SCN)",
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
      heading: "Business Documents, Evidence Trails & Operations",
      lead: "Upload and link transaction evidence with integrity verification, time-limited signed downloads, PDF summaries, exception queues, outbox diagnostics, and entity audit trails.",
      backToEntity: "Back to Entity Overview",
      readOnlyNotice:
        "Read-only mode in active entity: you can inspect documents, download with signed tokens, and export audit CSVs, while evidence uploads and outbox retries require write permissions.",
      governanceTitle: "Document Retention & Sharing Policy (Pending Approval)",
      governanceBody:
        "All business documents and evidence links are permanent and never mutate posted financial facts. No public URLs exist; every download validates the active session and a short-lived signed token.",
      kpiAriaLabel: "Documents and Operations KPI Summary",
      kpiTotalDocs: "Linked Documents & Evidence",
      kpiExceptions: "Active Exception Queue",
      kpiAuditEvents: "Entity Audit Trail Records",
      kpiOutboxStatus: "Integration Outbox (Failed / Pending)",
      kpiNoExceptions: "Clear",
      kpiExceptionsActive: "Needs Review",
      kpiOutboxHealthy: "Healthy",
      kpiOutboxFailedSuffix: "failed",
      uploadOpenButton: "Upload & Link Evidence",
      exportAuditCsvButton: "Export Audit CSV",
      refreshButton: "Refresh",
      searchPlaceholder: "Search document number, file, reference, or audit...",
      filterCategoryAll: "All Categories",
      tabDocuments: "Documents & Evidence",
      tabExceptionsOutbox: "Exceptions & Outbox",
      tabAudit: "Entity Audit Trail",
      drawerTitle: "Upload Document & Link to Source Transaction",
      drawerFileLabel: "Select File (PDF, PNG, JPEG, CSV, TXT · max 5 MB)",
      drawerCategoryLabel: "Evidence Category",
      drawerSourceModuleLabel: "Source Module",
      drawerSourceTypeLabel: "Source Document Type",
      drawerSourceNumberLabel: "Source Document Number",
      drawerSourceNumberPlaceholder: "e.g. PO-2026-00001 or INV-2026-00001",
      drawerSourceIdLabel: "Source Reference ID",
      drawerSourceIdPlaceholder: "e.g. PO-2026-00001",
      drawerNotesLabel: "Evidence Notes (Optional)",
      drawerNotesPlaceholder: "e.g. Validated Faktur Pajak for Q4 customer invoice.",
      drawerSubmit: "Upload & Link Evidence",
      drawerBusy: "Uploading...",
      drawerCancel: "Cancel",
      docsTitle: "Linked Business Documents & Evidence",
      docsEmpty: "No evidence documents have been linked in this entity yet.",
      colDocNumber: "Document #",
      colFile: "File",
      colCategory: "Category",
      colSourceRef: "Source Reference",
      colIntegrity: "Integrity (SHA-256)",
      colUploadedAt: "Uploaded (WIB)",
      colActions: "Actions",
      downloadButton: "Secure Download",
      pdfSummaryButton: "PDF Summary",
      exceptionsTitle: "Operational Exception Queue",
      exceptionsEmpty: "No open operational exceptions in this entity.",
      outboxTitle: "Integration Outbox Diagnostics",
      outboxEmpty: "No outbox messages recorded in this entity.",
      colTopic: "Topic",
      colStatus: "Status",
      colAttempts: "Attempts",
      colLastError: "Last Error",
      colCreatedAt: "Created (WIB)",
      retryButton: "Retry",
      auditTitle: "Entity Audit Trail (Immutable)",
      auditEmpty: "No audit events matched the current filter.",
      colEventType: "Event",
      colSubject: "Subject",
      colSummary: "Summary",
      colTime: "Timestamp (WIB)",
      successUploaded: "Evidence document uploaded, integrity verified, and linked.",
      successRetried: "Failed outbox message requeued to PENDING.",
      categoryLabels: {
        TAX_EVIDENCE: "Tax Evidence",
        DELIVERY_PROOF: "Delivery Proof (POD)",
        SUPPLIER_INVOICE: "Supplier Invoice",
        BANK_ADVICE: "Bank Advice",
        CONTRACT: "Commercial Contract",
        GENERAL: "General Document",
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
        insufficient_entity_permission: "Your active entity role grants do not permit this document action.",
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
