import { auditApi } from '@prototype'

/** Administration > Audit Log (read only). Answers from the prototype layer until the Seminary API exists. */
export const auditLogService = {
  list: () => auditApi.list(),
}
