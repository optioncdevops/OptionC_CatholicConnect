import { useSession } from '@app/stores/sessionStore'
import { PORTAL_ROLE } from '@app/types/session'

/** What the signed-in portal user is, from the session the API issued: the UI only previews the role rules, the API checks them again (README 10.1, RC17). */
export interface PortalRole {
  /** The Provincial: every presence of the congregation (or province); adds, transfers and assigns members. */
  isProvincial: boolean
  /** The Local Superior: the own house only; updates, never adds, transfers or assigns. */
  isLocalSuperior: boolean
  /** The house of a Local Superior (`undefined` for a Provincial). */
  houseId: number | undefined
  /** 1 Men, 2 Women (the Entrusted parish link is offered to a men's congregation only). */
  congregationType: number | undefined
}

/** The portal role of the signed-in user. */
export function usePortalRole(): PortalRole {
  const roleId = useSession((state) => state.user?.roleId)
  const houseId = useSession((state) => state.user?.houseId)
  const congregationType = useSession((state) => state.user?.congregationType)
  return {
    isProvincial: roleId === PORTAL_ROLE.provincial,
    isLocalSuperior: roleId === PORTAL_ROLE.localSuperior,
    houseId: houseId ?? undefined,
    congregationType,
  }
}
