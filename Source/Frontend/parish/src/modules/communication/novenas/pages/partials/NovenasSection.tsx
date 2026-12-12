import { useEffect, useState } from 'react'
import { BookOpen } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, EmptyState, Icon, Skeleton } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import { useCheckNovenaDay, useLeaveNovena, useNovenas } from '../../hooks/useNovenas'
import type { Novena } from '../../types/Novena.types'
import { NOVENA_PAGE_MAX, NOVENA_PAGE_STEP, toNovenaQuery } from '../../utils/novenaUtils'
import { NovenaCard } from './NovenaCard'
import { NovenaJoinModal } from './NovenaJoinModal'

interface NovenasSectionProps {
  pageTitle: string
  canWrite: boolean
  focusedNovenaId?: number
}

/**
 * The Novenas tab, as in the parish prototype: a one-line introduction and every novena as a card in a three-column grid,
 * with the Join and Edit dialogs and the Leave confirmation.
 */
export function NovenasSection({ pageTitle, canWrite, focusedNovenaId }: NovenasSectionProps) {
  //#region Hooks
  const checkDay = useCheckNovenaDay()
  const leave = useLeaveNovena()
  //#endregion

  //#region States
  const [pageSize, setPageSize] = useState(NOVENA_PAGE_STEP)
  const [dialogNovenaId, setDialogNovenaId] = useState<number>()
  const [toLeave, setToLeave] = useState<Novena | null>(null)
  const [toggling, setToggling] = useState<{ id: number; day: number }>()
  const novenas = useNovenas(toNovenaQuery(pageSize))
  //#endregion

  //#region Effects
  useEffect(() => {
    if (!focusedNovenaId || novenas.isLoading) return
    const card = document.getElementById(`cardNovena${intToText(focusedNovenaId)}`)
    card?.scrollIntoView({ behavior: 'smooth', block: 'center' })
  }, [focusedNovenaId, novenas.isLoading, novenas.data])
  //#endregion

  //#region Handlers
  const toggleDay = (novena: Novena, day: number) => {
    setToggling({ id: novena.id, day })
    checkDay.mutate({ id: novena.id, dayNo: day }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToggling(undefined) },
      onError: (e) => { notify.failure(pageTitle, e); setToggling(undefined) },
    })
  }

  const confirmLeave = () => {
    if (!toLeave) return
    leave.mutate(toLeave.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToLeave(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToLeave(null) },
    })
  }
  //#endregion

  //#region Render
  const items = novenas.data?.items ?? []
  const total = novenas.data?.totalCount ?? 0
  const dialogNovena = items.find((item) => item.id === dialogNovenaId)

  return (
    <Stack gap={4}>
      <Text id="txtNovenasIntro" tone="muted">A novena is nine days of prayer for a special intention. Join one and check off each day — we&apos;ll send a gentle reminder at the time you choose.</Text>
      <Show when={novenas.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(novenas.error)}</Alert>
      </Show>
      <Show when={novenas.isLoading}>
        <Grid cols={3} gap={4}>
          <Skeleton height="lg" />
          <Skeleton height="lg" />
          <Skeleton height="lg" />
        </Grid>
      </Show>
      <Show when={!novenas.isLoading && !novenas.error && items.length === 0}>
        <EmptyState title="No Novenas Yet" description="There are no novenas at the moment." icon={<Icon as={BookOpen} />} />
      </Show>
      <Grid cols={3} gap={4} align="stretch">
        {items.map((item) => (
          <NovenaCard
            key={item.id}
            novena={item}
            canWrite={canWrite}
            togglingDay={toggling?.id === item.id ? toggling.day : undefined}
            onToggleDay={toggleDay}
            onJoin={(novena) => { setDialogNovenaId(novena.id) }}
            onEdit={(novena) => { setDialogNovenaId(novena.id) }}
            onLeave={setToLeave}
          />
        ))}
      </Grid>
      <Show when={items.length < total && pageSize < NOVENA_PAGE_MAX}>
        <Row justify="center">
          <Button id="btnShowMoreNovenas" variant="outline" loading={novenas.isFetching} onClick={() => { setPageSize((current) => current + NOVENA_PAGE_STEP) }}>Show More</Button>
        </Row>
      </Show>

      {dialogNovena ? (
        <NovenaJoinModal key={dialogNovena.id} pageTitle={pageTitle} novena={dialogNovena} onClose={() => { setDialogNovenaId(undefined) }} />
      ) : null}

      <ConfirmDialog
        id="dlgLeaveNovena"
        open={toLeave !== null}
        title="Leave Novena"
        message="Are you sure to leave this novena? Your ticked days are removed."
        recordName={toLeave?.title}
        confirmLabel="Leave"
        tone="warning"
        loading={leave.isPending}
        onConfirm={confirmLeave}
        onCancel={() => { setToLeave(null) }}
      />
    </Stack>
  )
  //#endregion
}
