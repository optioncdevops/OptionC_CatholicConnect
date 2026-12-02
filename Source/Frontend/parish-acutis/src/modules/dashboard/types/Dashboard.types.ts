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
