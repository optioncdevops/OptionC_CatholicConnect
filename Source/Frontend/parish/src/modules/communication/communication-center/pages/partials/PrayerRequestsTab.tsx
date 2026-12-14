import { HandHeart } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Grid, Row, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, EmptyState, Icon, PrimaryCard, SecondaryCard, Skeleton } from '@app/components/ui'
import { RowList } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { useCommunicationAction, usePrayers } from '../../hooks/useCommunicationCenter'
import { communicationCenterService } from '../../services/communicationCenterService'
import { COMMUNICATION_PAGE_SIZE, isStillValid, prayerText, prayerVisibilityLabel } from '../../utils/communicationCenterUtils'

/** The first page of each prayer list. */
const FIRST_PAGE = { pageNumber: 1, pageSize: COMMUNICATION_PAGE_SIZE }

/** Submit a prayer request, my prayer requests, the parish prayer wall with "I Prayed", and the clergy-only requests (hidden for a member, whom the API refuses). */
export default function PrayerRequestsTab({ pageTitle }: { pageTitle: string }) {
  //#region Hooks
  const wall = usePrayers('GetPrayerWall', FIRST_PAGE)
  const mine = usePrayers('GetMyPrayerRequests', FIRST_PAGE)
  const clergy = usePrayers('GetClergyPrayerRequests', FIRST_PAGE)
  const prayed = useCommunicationAction(communicationCenterService.togglePrayed)
  //#endregion

  //#region Handlers
  const togglePrayed = (id: number) => {
    prayed.mutate(id, { onSuccess: (result) => { notify.result(pageTitle, result) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }
  //#endregion

  //#region Render
  const wallRows = wall.data?.items ?? []
  const mineRows = mine.data?.items ?? []
  const clergyRows = clergy.data?.items ?? []

  return (
    <Grid cols={2} align="start">
      <Stack gap={4}>
        <PrimaryCard id="cardMyPrayerRequests" title="My Prayer Requests">
          {mine.isLoading && <Skeleton height="lg" />}
          {mine.error && <Alert tone="danger" title={pageTitle}>{errorMessage(mine.error)}</Alert>}
          {mine.data && mineRows.length === 0 && <EmptyState compact title="No Prayer Requests" description="Your prayer requests are listed here." />}
          {mineRows.length > 0 && (
            <RowList
              id="rowMyPrayer"
              items={mineRows.map((m) => ({
                id: String(m.id),
                primary: prayerText(m),
                secondary: `${formatDate(m.createdAt)}, ${prayerVisibilityLabel(m.visibility)}, valid until ${formatDate(m.validUntil)}`,
                badge: <Badge tone={isStillValid(m.validUntil) ? 'info' : 'neutral'}>{isStillValid(m.validUntil) ? `${String(m.prayedCount)} Praying` : 'Expired'}</Badge>,
              }))}
            />
          )}
        </PrimaryCard>
        {!clergy.error && (
          <PrimaryCard id="cardClergyRequests" title="Clergy Only Requests" description="Shared with the parish clergy, until the Valid Until date.">
            {clergy.isLoading && <Skeleton height="lg" />}
            {clergy.data && clergyRows.length === 0 && <EmptyState compact title="No Clergy Only Requests" description="Requests shared with the clergy are listed here." />}
            {clergyRows.length > 0 && (
              <RowList
                id="rowClergyRequest"
                items={clergyRows.map((k) => ({
                  id: String(k.id),
                  primary: prayerText(k),
                  secondary: `${k.requestedBy}, ${k.category}, ${formatDate(k.createdAt)}, valid until ${formatDate(k.validUntil)}${k.priestContact ? ', asks for a priest to call' : ''}${k.includeAtMass ? ', include at Sunday Mass' : ''}`,
                  badge: <Badge tone={isStillValid(k.validUntil) ? 'info' : 'neutral'}>{isStillValid(k.validUntil) ? `Until ${formatDate(k.validUntil)}` : 'Expired'}</Badge>,
                }))}
              />
            )}
          </PrimaryCard>
        )}
      </Stack>
      <PrimaryCard id="cardPrayerWall" title="Parish Prayer Wall" description={`Tap "I Prayed" to let someone know the parish is praying with them. ${String(wall.data?.totalCount ?? 0)} requests.`}>
        <Stack gap={3}>
          {wall.isLoading && <Skeleton height="lg" />}
          {wall.error && <Alert tone="danger" title={pageTitle}>{errorMessage(wall.error)}</Alert>}
          {wall.data && wallRows.length === 0 && <EmptyState compact title="No Prayer Requests" description="Requests shared on the prayer wall are listed here." icon={<Icon as={HandHeart} />} />}
          {wallRows.map((w) => (
            <SecondaryCard key={w.id} id={`cardPrayer${String(w.id)}`}>
              <Stack gap={2}>
                <Text size="md">{prayerText(w)}</Text>
                <Row justify="between" wrap>
                  <Row gap={2} wrap>
                    <Text size="xs" tone="muted">{`${w.requestedBy}, ${formatDate(w.createdAt)}`}</Text>
                    <Badge tone="primary">{w.category}</Badge>
                    <Text size="xs" tone="muted">{`${String(w.prayedCount)} praying, until ${formatDate(w.validUntil)}`}</Text>
                  </Row>
                  <Button id={`btnPrayed${String(w.id)}`} size="sm" variant={w.prayedByMe ? 'primary' : 'outline'} startIcon={<Icon as={HandHeart} />} loading={prayed.isPending && prayed.variables === w.id} onClick={() => { togglePrayed(w.id) }}>{w.prayedByMe ? 'Prayed' : 'I Prayed'}</Button>
                </Row>
              </Stack>
            </SecondaryCard>
          ))}
        </Stack>
      </PrimaryCard>
    </Grid>
  )
  //#endregion
}
