import { useCallback } from 'react'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Row, Show, Stack, StatCard, Text } from '@app/components/layout'
import { Alert, Avatar, Button, PrimaryCard, Skeleton, TextLink } from '@app/components/ui'
import { featureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { toImageDataUrl } from '@app/utilities/imageData'
import { intToText } from '@app/utilities/valueConvert'
import { useParish360 } from '../hooks/useParish360'
import { entriesOfRegister, PARISH_360_COUNTS, PARISH_360_PATHS, parish360Address, parish360Facts, readableRegisters } from '../utils/parish360Utils'
import { Parish360ListCard } from './partials/Parish360ListCard'

const PAGE_TITLE = 'Parish 360 View'

/**
 * The Parish 360 View (`/parish-360`, feature 111, owner decision O5): a read-only summary of the signed-in parish: the profile, the counts of the cluster,
 * families, members and ministries, the clergy, the mission parishes, the latest entries of each register and the next activities. The server sends names
 * only for the sections the role may read (a role 10 Member sees the counts but no register entry); a link is shown only when the menu shows its page. The
 * parish's schools (legacy OptionC Diocese API) are not shown yet.
 */
export default function Parish360Page() {
  //#region Hooks
  const navigate = useNavigate()
  const menu = useSession((state) => state.menu)
  const view = useParish360()
  //#endregion

  //#region Functions
  /** The page `path` when the menu shows it, else undefined (no link). */
  const linkTo = useCallback((path: string): string | undefined => (featureAccess(menu, path).canRead ? path : undefined), [menu])
  //#endregion

  //#region Handlers
  const openParish = () => { void navigate(PARISH_360_PATHS.parish) }
  //#endregion

  //#region Render
  if (view.isLoading) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
        <Skeleton height="lg" />
        <Grid cols={3}>
          {PARISH_360_COUNTS.map((count) => <Skeleton key={count.id} height="lg" />)}
        </Grid>
        <Grid cols={2}>
          <Skeleton height="lg" />
          <Skeleton height="lg" />
        </Grid>
      </Stack>
    )
  }

  if (view.error || !view.data) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(view.error)}</Alert>
      </Stack>
    )
  }

  const { parish, access, counts, clergy, clusters, recentSacraments, upcomingActivities } = view.data
  const registers = readableRegisters(access)
  const parishPath = linkTo(PARISH_360_PATHS.parish)

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PrimaryCard
        id="cardParish360Profile"
        title="Parish Profile"
        actions={parishPath === undefined ? undefined : <Button id="btnParish360OpenParish" variant="ghost" size="sm" onClick={openParish}>View Parish</Button>}
      >
        <Stack gap={4}>
          <Row gap={4}>
            <Avatar name={parish.parishName} src={toImageDataUrl(parish.logo, parish.logoContentType)} size="lg" />
            <Stack gap={0}>
              <Text id="txtParish360ParishName" size="lg" weight="semibold">{parish.parishName}</Text>
              <Text id="txtParish360Address" tone="muted">{parish360Address(parish)}</Text>
            </Stack>
          </Row>
          <Grid cols={4}>
            {parish360Facts(parish).map((fact) => <Fact key={fact.id} id={fact.id} label={fact.label} value={fact.value} />)}
          </Grid>
        </Stack>
      </PrimaryCard>
      <PrimaryCard id="cardParish360Counts" title="Parish At A Glance">
        <Grid cols={3}>
          {PARISH_360_COUNTS.map((count) => {
            const path = linkTo(count.path)
            return (
              <Stack key={count.id} gap={1}>
                <StatCard label={count.label} value={intToText(counts[count.countKey])} />
                {path !== undefined && <TextLink id={`lnkParish360${count.id}`} to={path}>Open {count.label}</TextLink>}
              </Stack>
            )
          })}
        </Grid>
      </PrimaryCard>
      <Grid cols={2}>
        <Show when={access.canReadClergy}>
          <Parish360ListCard
            name="Parish360Clergy"
            title="Clergy"
            emptyTitle="No Pastor Assigned"
            viewAllPath={linkTo(PARISH_360_PATHS.ourPastors)}
            items={clergy.map((person) => ({ id: intToText(person.userId), primary: person.name, secondary: person.email, badge: person.roleName }))}
          />
        </Show>
        <Show when={access.canReadClusters}>
          <Parish360ListCard
            name="Parish360Cluster"
            title="Cluster"
            emptyTitle="No Mission Parishes"
            viewAllPath={linkTo(PARISH_360_PATHS.cluster)}
            items={clusters.map((cluster) => ({ id: intToText(cluster.id), primary: cluster.name, secondary: cluster.city, badge: cluster.code }))}
          />
        </Show>
        <Show when={access.canReadActivities}>
          <Parish360ListCard
            name="Parish360Activities"
            title="Upcoming Activities"
            emptyTitle="No Upcoming Activities"
            viewAllPath={linkTo(PARISH_360_PATHS.activities)}
            items={upcomingActivities.map((activity) => ({ id: intToText(activity.id), primary: activity.title, secondary: `${formatDateTime(activity.startsAt)} | ${activity.parentName}` }))}
          />
        </Show>
      </Grid>
      <Show when={registers.length > 0}>
        <PrimaryCard id="cardParish360Sacraments" title="Recent Sacraments">
          <Grid cols={2}>
            {registers.map((register) => {
              const listPath = linkTo(register.listPath)
              return (
                <Parish360ListCard
                  key={register.featureId}
                  name={`Parish360Register${intToText(register.featureId)}`}
                  level="secondary"
                  title={register.title}
                  emptyTitle="No Recent Entries"
                  viewAllPath={listPath}
                  items={entriesOfRegister(recentSacraments, register.featureId).map((entry) => ({
                    id: intToText(entry.id),
                    primary: entry.name,
                    secondary: formatDate(entry.sacramentDate),
                    openPath: listPath === undefined ? undefined : register.entryPath,
                    openId: entry.id,
                  }))}
                />
              )
            })}
          </Grid>
        </PrimaryCard>
      </Show>
    </Stack>
  )
  //#endregion
}
