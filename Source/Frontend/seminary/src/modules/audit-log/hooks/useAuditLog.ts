import { useQuery } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { auditLogService } from '../services/auditLogService'

export const auditLogKeys = {
  list: (seminaryId: number) => ['audit-log', seminaryId] as const,
}

export function useAuditLog() {
  const seminaryId = useSession((state) => state.user?.dioceseId) ?? 0
  return useQuery({ queryKey: auditLogKeys.list(seminaryId), queryFn: () => auditLogService.list(), select: (result) => result.data })
}
