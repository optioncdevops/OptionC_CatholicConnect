import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FormActions, Select } from '@app/components/formControls'
import { Grid, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, SecondaryCard, Skeleton } from '@app/components/ui'
import { toNumberOrUndefined } from '@app/utilities/valueConvert'
import { useSaveStaffAccess, useStaffAccess } from '../../hooks/useStaff'
import { ACCESS_LEVEL_OPTIONS, ADMIN_PORTAL_ROLE } from '../../utils/staffUtils'

export interface StaffAccessTabProps {
  staffId: number
  pageTitle: string
}

/**
 * The Access tab of a staff person who can sign in (IN9, Institution Admin only): None, View or Manage on each module the Admin may give (`Institution.ModuleFeature.IsGrantable`).
 * The API stores it in `Institution.UserModuleAccess`; the menu and every request read it, so it applies on the person's next sign-in (menu) and next request (rights).
 */
export function StaffAccessTab({ staffId, pageTitle }: StaffAccessTabProps) {
  //#region Hooks
  const access = useStaffAccess(staffId, true)
  const save = useSaveStaffAccess()
  //#endregion

  //#region States
  const [levels, setLevels] = useState<Record<number, string>>({})
  //#endregion

  //#region Functions
  const features = access.data?.features ?? []
  const isAdmin = access.data?.portalRole === ADMIN_PORTAL_ROLE
  const levelOf = (featureId: number, stored: number) => levels[featureId] ?? String(stored)
  //#endregion

  //#region Handlers
  const handleCancel = () => { setLevels({}) }

  const handleSave = () => {
    save.mutate(
      { staffId, features: features.map((feature) => ({ featureId: feature.featureId, accessLevel: toNumberOrUndefined(levelOf(feature.featureId, feature.accessLevel)) ?? 0 })) },
      {
        onSuccess: (result) => { notify.result(pageTitle, result); setLevels({}) },
        onError: (e) => { notify.failure(pageTitle, e) },
      },
    )
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={access.isLoading}>
        <Skeleton height="lg" />
      </Show>
      <Show when={access.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(access.error)}</Alert>
      </Show>
      <Show when={isAdmin}>
        <Alert tone="info" title="Institution Admin">This person is an Institution Admin and has access to every module.</Alert>
      </Show>
      <Show when={access.data && !isAdmin}>
        <SecondaryCard>
          <Stack gap={3}>
            <Text id="txtAccessHint" tone="muted">View lets the person open a module; Manage also lets the person change it. The menu follows on the next sign-in.</Text>
            <Grid cols={2}>
              {features.map((feature) => (
                <Select
                  key={feature.featureId}
                  id={`ddlAccess${String(feature.featureId)}`}
                  label={feature.title}
                  searchable={false}
                  clearable={false}
                  options={ACCESS_LEVEL_OPTIONS}
                  value={levelOf(feature.featureId, feature.accessLevel)}
                  onChange={(value) => { setLevels((current) => ({ ...current, [feature.featureId]: value ?? '0' })) }}
                  placeholder="Select access"
                />
              ))}
            </Grid>
          </Stack>
        </SecondaryCard>
        <FormActions variant="inline">
          <Button id="btnSaveAccess" variant="primary" startIcon={<Icon as={Save} />} loading={save.isPending} onClick={handleSave}>Save</Button>
          <Button id="btnCancelAccess" variant="outline" startIcon={<Icon as={X} />} disabled={save.isPending || Object.keys(levels).length === 0} onClick={handleCancel}>Cancel</Button>
        </FormActions>
      </Show>
    </Stack>
  )
  //#endregion
}
