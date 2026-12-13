import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { CommonModule } from '@angular/common';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { AuthService } from '../../services/auth.service';
import { NotificationService } from '../../services/notification.service';
import { matchesTokens, tokenize } from '../../services/search.util';
import { InventoryService } from '../../services/inventory.service';
import { InventoryItem } from '../../services/asset.model';
import { AddInventoryDialogComponent } from '../add-inventory-dialog/add-inventory-dialog.component';

@Component({
  selector: 'app-inventory-list',
  standalone: true,
  imports: [CommonModule, MatTableModule, MatButtonModule, MatIconModule, MatDialogModule],
  templateUrl: './inventory-list.component.html',
  styleUrl: './inventory-list.component.scss'
})
export class InventoryListComponent implements OnInit {
  items: InventoryItem[] = [];
  filtered: InventoryItem[] = [];
  query = '';
  displayedColumns: string[] = ['name', 'sku', 'quantity', 'category', 'location', 'actions'];

  constructor(
    private inventoryService: InventoryService,
    private dialog: MatDialog,
    public auth: AuthService,
    private route: ActivatedRoute,
    private router: Router,
    private notify: NotificationService
  ) {}

  ngOnInit(): void {
    this.route.queryParamMap.subscribe((params) => {
      this.query = params.get('q') ?? '';
      this.applyFilter();
    });
    this.load();
  }

  applyFilter(): void {
    const tokens = tokenize(this.query);
    this.filtered = this.items.filter((i) => matchesTokens(tokens, i.name, i.sku, i.category, i.location));
  }

  clearSearch(): void {
    this.router.navigate([], { queryParams: { q: null }, queryParamsHandling: 'merge' });
  }

  load(): void {
    this.inventoryService.getAll().subscribe({
      next: (data) => {
        this.items = data;
        this.applyFilter();
      },
      error: (err) => this.notify.error(err, 'Could not load inventory.')
    });
  }

  openAddDialog(): void {
    const ref = this.dialog.open(AddInventoryDialogComponent);
    ref.afterClosed().subscribe((newItem) => {
      if (!newItem) return;
      this.inventoryService.create(newItem).subscribe({
        next: () => this.load(),
        error: (err) => this.notify.error(err, 'The item could not be created.')
      });
    });
  }

  openEditDialog(item: InventoryItem): void {
    const ref = this.dialog.open(AddInventoryDialogComponent, { data: item });
    ref.afterClosed().subscribe((updated) => {
      if (!updated) return;
      this.inventoryService.update(item.id, { ...updated, id: item.id }).subscribe({
        next: () => this.load(),
        error: (err) => this.notify.error(err, 'The item could not be updated.')
      });
    });
  }

  deleteItem(item: InventoryItem): void {
    if (!confirm(`Delete "${item.name}"? This cannot be undone.`)) return;
    this.inventoryService.delete(item.id).subscribe({
      next: () => this.load(),
      error: (err) => this.notify.error(err, 'The item could not be deleted.')
    });
  }
}