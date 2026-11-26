import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Select } from '@app/components/form'
import { PageHeader, Show, Grid, Stack } from '@app/components/layout'
import { Alert, PageSpinner, PrimaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useRoleRightRoles } from '../hooks/useRoleRights'
import { ROLE_RIGHT_PATH, toRoleOptions } from '../utils/roleRightUtils'
import { RoleRightGrid } from './partials/RoleRightGrid'

const PAGE_TITLE = 'User Rights'

/**
 * User Rights: the access of a role to every page of the portal (None, Read Only or Read/Write) in the signed-in organisation. The first role is chosen at
 * the start; a Read Only role sees the grid without Save.
 */
export default function RoleRightPage() {
  //#region Hooks
  const access = useFeatureAccess(ROLE_RIGHT_PATH)
  const roles = useRoleRightRoles()
  //#endregion

  //#region States
  const [picked, setPicked] = useState<string | null>(null)
  //#endregion

  //#region Functions
  const options = toRoleOptions(roles.data ?? [])
  const roleId = toPositiveInt(picked) ?? roles.data?.[0]?.roleId
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={roles.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={roles.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(roles.error)}</Alert>
      </Show>
      <Show when={roleId !== undefined}>
        <PrimaryCard>
          <Stack gap={3}>
            <Grid cols={3}>
              <Select id="ddlRoleRightRole" label="Role" options={options} value={picked ?? options[0]?.value} onChange={setPicked} clearable={false} searchable={false} />
            </Grid>
            {roleId !== undefined && <RoleRightGrid key={roleId} roleId={roleId} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
          </Stack>
        </PrimaryCard>
      </Show>
    </Stack>
  )
  //#endregion
}
