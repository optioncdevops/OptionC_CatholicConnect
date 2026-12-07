/** The parish header of the 360 View (the dashboard header, `DashboardParishResult`). */
export interface Parish360Parish {
  parishName: string
  addressLine1: string
  addressLine2?: string | null
  city: string
  stateName?: string | null
  zipCode: string
  countryName?: string | null
  dioceseName: string
  vicariateName?: string | null
  patron: string
  /** ISO date-time of the start of the parish. */
  startedOn: string
  /** ISO date-time of the establishment of the parish. */
  establishedOn: string
  mobile: string
  email: string
  pastorName?: string | null
  pastorEmail?: string | null
  pastorMobile?: string | null
  /** The logo as base64, or null when the parish has none. */
  logo?: string | null
  logoContentType?: string | null
}

/** The sections with names the caller's role may read (`Parish360AccessResult`); a section it may not read is sent empty. */
export interface Parish360Access {
  canReadClergy: boolean
  canReadClusters: boolean
  canReadActivities: boolean
  canReadBaptisms: boolean
  canReadEucharists: boolean
  canReadConfirmations: boolean
  canReadMatrimonies: boolean
  canReadAnointings: boolean
  canReadFunerals: boolean
}

/** The counts of the live rows of the parish (`Parish360CountResult`), sent to every caller. */
export interface Parish360Counts {
  missionParishes: number
  families: number
  members: number
  councils: number
  associations: number
  communities: number
  baseCommunities: number
  programs: number
  institutions: number
}

/** The parish priest or one clergy member (`ParishClergyResult`): `roleName` is "Parish Priest" for the parish priest (`isParishPriest`), otherwise the role name. */
export interface Parish360Clergy {
  userId: number
  name: string
  email: string
  roleId: number
  roleName: string
  isParishPriest: boolean
}

/** One mission parish of the cluster (`MissionParishLinkResult`). */
export interface Parish360Cluster {
  id: number
  code: string
  name: string
  patron: string
  city: string
}

/** One recent register entry (`Parish360SacramentResult`): the menu feature of the register, the entry, the name and the ISO date. */
export interface Parish360Sacrament {
  featureId: number
  id: number
  name: string
  sacramentDate: string
}

/** One upcoming activity (`ActivityCalendarResult`). */
export interface Parish360Activity {
  id: number
  title: string
  /** ISO date-time of the start. */
  startsAt: string
  status?: number | null
  parentKind: number
  parentId?: number | null
  parentName: string
}

/** The answer of `Parish360/GetParish360`. */
export interface Parish360 {
  parish: Parish360Parish
  access: Parish360Access
  counts: Parish360Counts
  clergy: Parish360Clergy[]
  clusters: Parish360Cluster[]
  recentSacraments: Parish360Sacrament[]
  upcomingActivities: Parish360Activity[]
}

/** A register of the recent sacraments section: its menu feature, its title, its access flag and its pages. */
export interface Parish360Register {
  featureId: number
  title: string
  accessKey: keyof Parish360Access
  /** The register's list page (View All). */
  listPath: string
  /** The page that opens one entry (`state: { id }`; Read Only shows it as View). */
  entryPath: string
}

/** A count of the glance section: its label, its value key and the page it opens. */
export interface Parish360CountDefinition {
  id: string
  label: string
  countKey: keyof Parish360Counts
  path: string
}
