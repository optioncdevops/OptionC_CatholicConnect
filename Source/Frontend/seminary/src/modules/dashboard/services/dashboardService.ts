import { dashboardApi } from '@prototype'

/** The Dashboard of the staff. Answers from the prototype layer until the Seminary API exists. */
export const dashboardService = {
  get: () => dashboardApi.get(),
}
