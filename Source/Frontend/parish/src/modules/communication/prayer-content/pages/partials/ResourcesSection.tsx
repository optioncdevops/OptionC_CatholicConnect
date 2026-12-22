import { useCallback, useMemo, useState } from 'react'
import { BookOpen, Church, ExternalLink, LayoutDashboard, Link, Pencil, Plus, Search, Trash2 } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { RowActionsMenu, type RowActionItem } from '@app/components/dataTable'
import { InputField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, IconBadge, Skeleton, Tabs, TextLink } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { useDebounce } from '@app/hooks/useDebounce'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteResource, useResources } from '../../hooks/usePrayerContent'
import type { ResourceRow } from '../../types/PrayerContent.types'
import { isAccessDenied, resourceKindLabel } from '../../utils/prayerContentUtils'
import { ResourceModal } from './ResourceModal'

interface ResourcesSectionProps {
  pageTitle: string
  canWrite: boolean
}

type ResourceFilter = 'all' | 'churchWide' | 'parish'

/** The most resources one list call returns (the API page limit). */
const RESOURCE_LIST_SIZE = 100

/** The search wait in milliseconds before the list is asked again. */
const SEARCH_DELAY_MS = 300

/** The Resource Library: a search box and All / Church-Wide / Parish tabs with counts, then a Church-Wide group (read only) and a Parish group of resource cards, each with its type, an Open Resource link and, for a parish resource, Edit and Delete. */
export function ResourcesSection({ pageTitle, canWrite }: ResourcesSectionProps) {
  //#region Hooks
  const remove = useDeleteResource()
  //#endregion

  //#region States
  const [filter, setFilter] = useState<ResourceFilter>('all')
  const [search, setSearch] = useState('')
  const [editing, setEditing] = useState<ResourceRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<ResourceRow | null>(null)
  const term = useDebounce(search.trim(), SEARCH_DELAY_MS)
  const { data, isLoading, error } = useResources({ pageNumber: 1, pageSize: RESOURCE_LIST_SIZE, search: term === '' ? undefined : term, sortBy: 'title' })
  //#endregion

  //#region Functions
  const rowActions = useCallback((row: ResourceRow): RowActionItem[] => [
    { key: 'edit', id: 'menuItemEditResource', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } },
    { key: 'delete', id: 'menuItemDeleteResource', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
  ], [])

  const groups = useMemo(() => {
    const items = data?.items ?? []
    return { churchWide: items.filter((row) => row.isChurchWide), parish: items.filter((row) => !row.isChurchWide) }
  }, [data])
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  const total = groups.churchWide.length + groups.parish.length
  const shown = [
    ...(filter !== 'parish' ? [{ key: 'churchWide', heading: 'Church-Wide Resources', description: 'Centrally managed Catholic resources for all parishes.', icon: Church, rows: groups.churchWide }] : []),
    ...(filter !== 'churchWide' ? [{ key: 'parish', heading: 'Parish Resources', description: 'Resources managed by your parish.', icon: Link, rows: groups.parish }] : []),
  ].filter((group) => group.rows.length > 0)

  const card = (row: ResourceRow) => {
    const key = intToText(row.id)
    const editable = canWrite && !row.isChurchWide
    return (
      <Card
        key={row.id}
        id={`cardResource${key}`}
        title={row.title}
        description={row.description ?? resourceKindLabel(row.kind)}
        icon={<Icon as={row.isChurchWide ? BookOpen : Link} />}
        actions={row.isChurchWide ? <Badge tone="neutral">Church-Wide</Badge> : editable ? <RowActionsMenu rowDomId={`cardResource${key}`} suffix={key} rowLabel={row.title} items={rowActions(row)} /> : undefined}
        footer={(
          <Row justify="between" gap={3} wrap>
            <Row gap={2}>
              <Icon as={Link} size="xs" />
              <Text size="xs" tone="muted">{resourceKindLabel(row.kind)}</Text>
            </Row>
            <Row gap={3}>
              {row.url ? (
                <TextLink id={`lnkResourceOpen${key}`} href={row.url}>
                  <Row gap={1}>Open Resource<Icon as={ExternalLink} size="xs" /></Row>
                </TextLink>
              ) : <Text size="xs" tone="muted">{row.hasFile ? 'File Attached' : 'No Link'}</Text>}
            </Row>
          </Row>
        )}
      />
    )
  }

  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={!isAccessDenied(error)}>
        <Card
          id="cardResources"
          title="Resource Library"
          description="Explore Catholic teachings, prayers and spiritual resources."
          icon={<Icon as={BookOpen} />}
          header="band"
          actions={canWrite ? <Button id="btnAddResource" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Resource</Button> : undefined}
        >
          <Stack gap={4}>
            <Grid cols="1-2" align="center">
              <InputField id="txtSearchResources" type="search" label="Search Resources" hideLabel placeholder="Search resources..." startIcon={<Icon as={Search} size="sm" />} value={search} onChange={(event) => { setSearch(event.target.value) }} />
              <Tabs
                id="tabsResources"
                value={filter}
                onChange={setFilter}
                items={[
                  { key: 'all', label: `All (${intToText(total)})`, icon: <Icon as={LayoutDashboard} /> },
                  { key: 'churchWide', label: `Church-Wide (${intToText(groups.churchWide.length)})`, icon: <Icon as={Church} /> },
                  { key: 'parish', label: `Parish (${intToText(groups.parish.length)})`, icon: <Icon as={Link} /> },
                ]}
              />
            </Grid>
            <Show when={isLoading}><Skeleton height="lg" /></Show>
            <Show when={!isLoading && !error && shown.length === 0}>
              <EmptyState title="No Resources" description={term === '' ? 'Add the external links and parish items members see.' : 'No resource matches your search.'} icon={<Icon as={BookOpen} />} />
            </Show>
            {shown.map((group) => (
              <Stack key={group.key} gap={3}>
                <Row justify="between" gap={3}>
                  <Row gap={3}>
                    <IconBadge icon={<Icon as={group.icon} />} size="md" />
                    <Stack gap={0}>
                      <Text id={`txtResourceGroup${group.key}`} weight="semibold">{group.heading}</Text>
                      <Text size="sm" tone="muted">{group.description}</Text>
                    </Stack>
                  </Row>
                  <Badge tone="primary">{`${intToText(group.rows.length)} ${group.rows.length === 1 ? 'Resource' : 'Resources'}`}</Badge>
                </Row>
                <Grid cols="cards-3" align="stretch">{group.rows.map(card)}</Grid>
              </Stack>
            ))}
          </Stack>
        </Card>
      </Show>      {adding ? <ResourceModal pageTitle={pageTitle} row={null} onClose={() => { setAdding(false) }} /> : null}
      {editing ? <ResourceModal pageTitle={pageTitle} row={editing} onClose={() => { setEditing(null) }} /> : null}
      <ConfirmDialog
        id="dlgDeleteResource"
        open={toDelete !== null}
        title="Delete Resource"
        message="Are you sure to delete this resource?"
        recordName={toDelete?.title}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}


