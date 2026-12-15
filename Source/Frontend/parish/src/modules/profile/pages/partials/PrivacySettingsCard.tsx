import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { CommonSwitch } from '@app/components/formControls'
import { Stack, Text } from '@app/components/layout'
import { Alert, EmptyState, PrimaryCard, SecondaryCard, Skeleton } from '@app/components/ui'
import { RowList } from '@app/components/workspace'
import { useDirectoryListing, useSaveDirectoryListing } from '../../hooks/useProfile'
import type { DirectoryListingInput } from '../../types/Profile.types'
import { DIRECTORY_LISTING_OPTIONS, withListingChange } from '../../utils/profileUtils'

interface PrivacySettingsCardProps {
  /** The title of the page: the title of every toast and of the failed-load alert (rule F-11). */
  pageTitle: string
}

/**
 * Privacy Settings of Account & Security: the Community Directory group, whether the user's household is listed in the member directory and which
 * details it shares. Every switch saves at once and applies for every viewer, staff included (the API decides; a household that never chose is not
 * listed). Any family member with a sign-in may change it. A user who belongs to no family of the parish sees a note instead of the switches.
 */
export function PrivacySettingsCard({ pageTitle }: PrivacySettingsCardProps) {
  //#region Hooks
  const listing = useDirectoryListing()
  const save = useSaveDirectoryListing()
  //#endregion

  //#region Handlers
  const change = (key: keyof DirectoryListingInput, value: boolean) => {
    if (!listing.data) return
    save.mutate(withListingChange(listing.data, key, value), {
      onSuccess: (result) => { notify.result(pageTitle, result) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }
  //#endregion

  //#region Render
  const mine = listing.data
  return (
    <PrimaryCard id="cardPrivacySettings" title="Privacy Settings">
      <Stack gap={4}>
        <Text tone="muted">Parish clergy and office staff can always see your record to serve you. These settings control what other parishioners can see.</Text>
        <SecondaryCard id="cardPrivacyDirectory" title="Community Directory">
          {listing.error ? (
            <Alert tone="danger" title={pageTitle}>{errorMessage(listing.error)}</Alert>
          ) : listing.isLoading ? (
            <Skeleton height="lg" />
          ) : mine ? (
            <Stack gap={4}>
              <RowList
                id="rowListing"
                items={[
                  {
                    id: 'IsListed',
                    primary: 'List My Household In The Member Directory',
                    secondary: 'Only signed-in parishioners of your parish can see the directory.',
                    action: <CommonSwitch name="chkListingIsListed" label="List My Household In The Member Directory" hideLabel checked={mine.isListed} disabled={save.isPending} onCheckedChange={(value) => { change('isListed', value) }} />,
                  },
                  ...DIRECTORY_LISTING_OPTIONS.map((option) => ({
                    id: option.id,
                    primary: option.label,
                    action: <CommonSwitch name={option.id} label={option.label} hideLabel checked={mine[option.key]} disabled={save.isPending || !mine.isListed} onCheckedChange={(value) => { change(option.key, value) }} />,
                  })),
                ]}
              />
              <Text size="sm" tone="muted">Children's details are never shown beyond first names. The directory may not be used for business, fundraising or political mailings.</Text>
            </Stack>
          ) : (
            <EmptyState compact title="No Household" description="Your account is not linked to a family of this parish, so there is no household to list." />
          )}
        </SecondaryCard>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
