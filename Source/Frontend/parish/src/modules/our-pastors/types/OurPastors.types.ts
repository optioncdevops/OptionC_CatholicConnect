/** One member of the parish clergy (`ParishProfile/GetPastors`): the pastor first, then the associate and assistant pastors. */
export interface PastorRow {
  userId: number
  name: string
  email: string
  /** 6 Pastor, 11 Associate Pastor, 12 Assistant Pastor. */
  roleId: number
  roleName: string
}
