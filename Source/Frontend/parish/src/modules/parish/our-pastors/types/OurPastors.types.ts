/** One member of the parish clergy (`ParishProfile/GetPastors`): the parish priest first, then the pastors, the associate and the assistant pastors. */
export interface PastorRow {
  userId: number
  name: string
  email: string
  /** 6 Pastor (the parish priest too), 11 Associate Pastor, 12 Assistant Pastor. */
  roleId: number
  /** "Parish Priest" for the parish priest, otherwise the role name. */
  roleName: string
  isParishPriest: boolean
}
