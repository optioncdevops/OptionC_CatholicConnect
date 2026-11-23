import { useQuery } from '@tanstack/react-query'
import { unwrapEnvelope, type ApiResponse } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { useSession } from '@app/stores/sessionStore'

/** The portal roles of `Congregation.ModuleFeature` (`roleId` of the session user). */
const PORTAL_ROLE = Object.freeze({ provincial: 1, localSuperior: 2 } as const)

/**
 * The congregation fields of the signed-in user (the `user` of `Authentication/GetSession`) that the shared session does not keep: the shared
 * `SessionUser` (rule F-15) carries the id, name, e-mail and role only for this app.
 */
interface CongregationSessionUser {
  congregationId: number
  congregationName: string
  /** 1 Men, 2 Women. */
  congregationType: number
  provinceId: number | null
  provinceName: string | null
  houseId: number | null
  houseName: string | null
}

/** The answer of `Authentication/GetSession` (only the `user` is read here; the menu and roles are stored at sign-in). */
interface CongregationSessionAnswer {
  user: CongregationSessionUser
}

/** What the signed-in portal user is: the UI only previews the role rules, the API checks them again (README 10.1, RC17). */
export interface PortalRole {
  /** The Provincial: every presence of the congregation (or province); adds, transfers and assigns members. */
  isProvincial: boolean
  /** The Local Superior: the own house only; updates, never adds, transfers or assigns. */
  isLocalSuperior: boolean
  /** The house of a Local Superior (`undefined` for a Provincial or while the session loads). */
  houseId: number | undefined
  /** 1 Men, 2 Women (`undefined` while the session loads). */
  congregationType: number | undefined
  /** The congregation of the account (`undefined` while the session loads). */
  congregationName: string | undefined
  /** True while `Authentication/GetSession` is read for the first time. */
  isLoading: boolean
  /** The failure of `Authentication/GetSession`, if any. */
  error: Error | null
}

const getSession = async () =>
  unwrapEnvelope(await httpClient.get<ApiResponse<CongregationSessionAnswer>>(apiPath('congregation', 'Authentication', 'GetSession')))

/**
 * The portal role of the signed-in user: the role from the stored session (`roleId`, from the token the API issued), the congregation, province
 * and house from `Authentication/GetSession` (read once per user and cached for the life of the page).
 */
export function usePortalRole(): PortalRole {
  const userId = useSession((state) => state.user?.id)
  const roleId = useSession((state) => state.user?.roleId)
  const session = useQuery({
    queryKey: ['congregation-session', userId] as const,
    queryFn: getSession,
    select: (result) => result.data.user,
    enabled: userId !== undefined,
    staleTime: Infinity,
  })
  return {
    isProvincial: roleId === PORTAL_ROLE.provincial,
    isLocalSuperior: roleId === PORTAL_ROLE.localSuperior,
    houseId: session.data?.houseId ?? undefined,
    congregationType: session.data?.congregationType,
    congregationName: session.data?.congregationName,
    isLoading: session.isLoading,
    error: session.error,
  }
}
