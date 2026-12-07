/** The counts of one kind of record (dioceses or parishes): the total and the number in each Customers Type (`Dashboard/GetDashboardSummary`). */
export interface DashboardCount {
  total: number
  activeCustomers: number
  nonCustomers: number
  formerCustomers: number
  temporarilyClosed: number
}

/** The dashboard figures: the dioceses and the main parishes. */
export interface DashboardSummary {
  dioceses: DashboardCount
  parishes: DashboardCount
}

/** The number of institutions of one owner kind (1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic). */
export interface InstitutionOwnerKindCount {
  sponsorKind: number
  name: string
  institutionCount: number
}

/** The number of institutions of one diocese. */
export interface InstitutionDioceseCount {
  dioceseId: number
  dioceseName: string
  institutionCount: number
}

/** The dashboard figures of the institution register of every diocese (`Institution/GetInstitutionSummary`). */
export interface InstitutionSummary {
  totalCount: number
  activeCount: number
  closedCount: number
  dioceseCount: number
  ownerKinds: InstitutionOwnerKindCount[]
  topDioceses: InstitutionDioceseCount[]
}
