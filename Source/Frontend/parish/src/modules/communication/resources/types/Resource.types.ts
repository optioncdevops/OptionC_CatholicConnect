/** One resource (`ResourceItemResult`): a title, a description and an address (empty when there is none). */
export interface ResourceItem {
  id: number
  title: string
  description: string
  url: string
  /** True when the parish uploaded a file for the resource; `fileName` is its original name. */
  hasFile: boolean
  fileName: string
}

/** The answer of `GetResources` (`ResourcesResult`): the Catholic links and the resources of the parish. */
export interface ResourcesData {
  links: ResourceItem[]
  parishResources: ResourceItem[]
}
