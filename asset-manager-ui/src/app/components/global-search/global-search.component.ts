import { CommonModule } from '@angular/common';
import { Component, ElementRef, HostListener, ViewChild, computed, signal } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { Router } from '@angular/router';
import { ASSET_STATUS_CLASSES, ASSET_STATUS_LABELS } from '../../services/asset.model';
import { HighlightPart, highlight, matchesTokens, tokenize } from '../../services/search.util';
import { SearchIndex, SearchService } from '../../services/search.service';

type HitKind = 'asset' | 'employee' | 'inventory';

interface SearchHit {
  kind: HitKind;
  id: number;
  flatIndex: number;
  title: HighlightPart[];
  subtitle: HighlightPart[];
  badge?: string;
  badgeClass?: string;
  meta?: string;
  /** Text used to filter the list page after the hit is opened. */
  listQuery: string;
}

interface SearchGroup {
  kind: HitKind;
  label: string;
  icon: string;
  route: string;
  total: number;
  hits: SearchHit[];
}

const MAX_HITS_PER_GROUP = 5;
const REFRESH_AFTER_MS = 10_000;

@Component({
  selector: 'app-global-search',
  standalone: true,
  imports: [CommonModule, MatIconModule],
  templateUrl: './global-search.component.html',
  styleUrl: './global-search.component.scss'
})
export class GlobalSearchComponent {
  @ViewChild('input') private inputRef?: ElementRef<HTMLInputElement>;

  query = signal('');
  open = signal(false);
  loading = signal(false);
  activeIndex = signal(-1);

  private index = signal<SearchIndex | null>(null);
  private lastLoaded = 0;

  private tokens = computed(() => tokenize(this.query()));

  groups = computed<SearchGroup[]>(() => {
    const index = this.index();
    const tokens = this.tokens();
    if (!index || tokens.length === 0) return [];

    let flatIndex = 0;
    const toParts = (text: string) => highlight(text, tokens);

    const assetHits = index.assets
      .filter((a) =>
        matchesTokens(tokens, a.name, a.type, a.serialNumber, a.assignedToEmployee?.fullName, ASSET_STATUS_LABELS[a.status]))
      .map((a) => ({
        kind: 'asset' as const,
        id: a.id,
        title: toParts(a.name),
        subtitle: toParts(
          [a.type, a.serialNumber, a.assignedToEmployee?.fullName].filter(Boolean).join(' · ')
        ),
        badge: ASSET_STATUS_LABELS[a.status],
        badgeClass: ASSET_STATUS_CLASSES[a.status],
        listQuery: a.serialNumber
      }));

    const employeeHits = index.employees
      .filter((e) => matchesTokens(tokens, e.fullName, e.email, e.department, e.position))
      .map((e) => ({
        kind: 'employee' as const,
        id: e.id,
        title: toParts(e.fullName),
        subtitle: toParts([e.position, e.department].filter(Boolean).join(' · ')),
        meta: e.email,
        listQuery: e.email
      }));

    const inventoryHits = index.inventory
      .filter((i) => matchesTokens(tokens, i.name, i.sku, i.category, i.location))
      .map((i) => ({
        kind: 'inventory' as const,
        id: i.id,
        title: toParts(i.name),
        subtitle: toParts([i.sku, i.category, i.location].filter(Boolean).join(' · ')),
        badge: i.quantity === 0 ? 'Out of stock' : i.quantity <= 5 ? `Low · ${i.quantity}` : `${i.quantity} in stock`,
        badgeClass: i.quantity <= 5 ? 'status-repair' : 'status-instock',
        listQuery: i.sku
      }));

    const build = (
      kind: HitKind,
      label: string,
      icon: string,
      route: string,
      hits: Omit<SearchHit, 'flatIndex'>[]
    ): SearchGroup => ({
      kind,
      label,
      icon,
      route,
      total: hits.length,
      hits: hits.slice(0, MAX_HITS_PER_GROUP).map((hit) => ({ ...hit, flatIndex: flatIndex++ }))
    });

    return [
      build('asset', 'Assets', 'devices', '/assets', assetHits),
      build('employee', 'Employees', 'person', '/employees', employeeHits),
      build('inventory', 'Inventory', 'inventory_2', '/inventory', inventoryHits)
    ].filter((group) => group.total > 0);
  });

  flatHits = computed(() => this.groups().flatMap((group) => group.hits));

  browse = computed(() => {
    const index = this.index();
    return [
      { label: 'Assets', icon: 'devices', route: '/assets', count: index?.assets.length ?? null },
      { label: 'Employees', icon: 'person', route: '/employees', count: index?.employees.length ?? null },
      { label: 'Inventory', icon: 'inventory_2', route: '/inventory', count: index?.inventory.length ?? null }
    ];
  });

  constructor(private searchService: SearchService, private router: Router, private host: ElementRef<HTMLElement>) {}

  onFocus(): void {
    this.open.set(true);
    this.refresh();
  }

  onInput(value: string): void {
    this.query.set(value);
    this.activeIndex.set(this.flatHits().length > 0 ? 0 : -1);
    this.open.set(true);
  }

  clear(event?: Event): void {
    event?.preventDefault();
    this.query.set('');
    this.activeIndex.set(-1);
    this.inputRef?.nativeElement.focus();
  }

  openHit(hit: SearchHit): void {
    const route = hit.kind === 'asset' ? '/assets' : hit.kind === 'employee' ? '/employees' : '/inventory';
    this.go(route, hit.listQuery);
  }

  go(route: string, q: string): void {
    this.router.navigate([route], { queryParams: { q: q || null } });
    this.close(true);
  }

  isActive(hit: SearchHit): boolean {
    return hit.flatIndex === this.activeIndex();
  }

  optionId(hit: SearchHit): string {
    return `search-option-${hit.flatIndex}`;
  }

  onKeydown(event: KeyboardEvent): void {
    const hits = this.flatHits();

    switch (event.key) {
      case 'ArrowDown':
        event.preventDefault();
        this.open.set(true);
        if (hits.length > 0) this.activeIndex.set((this.activeIndex() + 1) % hits.length);
        this.scrollActiveIntoView();
        break;
      case 'ArrowUp':
        event.preventDefault();
        if (hits.length > 0) this.activeIndex.set((this.activeIndex() - 1 + hits.length) % hits.length);
        this.scrollActiveIntoView();
        break;
      case 'Enter': {
        event.preventDefault();
        const active = hits[this.activeIndex()];
        if (active) {
          this.openHit(active);
        } else if (this.groups().length > 0) {
          this.go(this.groups()[0].route, this.query().trim());
        }
        break;
      }
      case 'Escape':
        event.preventDefault();
        this.close(true);
        break;
    }
  }

  @HostListener('document:keydown', ['$event'])
  onGlobalKeydown(event: KeyboardEvent): void {
    const target = event.target as HTMLElement | null;
    const typing =
      !!target && (target.tagName === 'INPUT' || target.tagName === 'TEXTAREA' || target.isContentEditable);

    const isShortcut = (event.key === 'k' && (event.ctrlKey || event.metaKey)) || (event.key === '/' && !typing);
    if (!isShortcut) return;

    event.preventDefault();
    this.inputRef?.nativeElement.focus();
    this.inputRef?.nativeElement.select();
  }

  @HostListener('document:mousedown', ['$event'])
  onDocumentMouseDown(event: MouseEvent): void {
    if (this.open() && !this.host.nativeElement.contains(event.target as Node)) {
      this.close(false);
    }
  }

  private close(resetQuery: boolean): void {
    this.open.set(false);
    this.activeIndex.set(-1);
    if (resetQuery) {
      this.query.set('');
      this.inputRef?.nativeElement.blur();
    }
  }

  private refresh(): void {
    const stale = Date.now() - this.lastLoaded > REFRESH_AFTER_MS;
    if (this.index() && !stale) return;

    if (!this.index()) this.loading.set(true);
    this.searchService.load().subscribe((index) => {
      this.index.set(index);
      this.lastLoaded = Date.now();
      this.loading.set(false);
      if (this.tokens().length > 0 && this.activeIndex() < 0 && this.flatHits().length > 0) {
        this.activeIndex.set(0);
      }
    });
  }

  private scrollActiveIntoView(): void {
    setTimeout(() => {
      this.host.nativeElement.querySelector('.hit.active')?.scrollIntoView({ block: 'nearest' });
    });
  }
}
