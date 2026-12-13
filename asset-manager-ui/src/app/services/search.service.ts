import { Injectable } from '@angular/core';
import { Observable, catchError, forkJoin, of } from 'rxjs';
import { Asset, Employee, InventoryItem } from './asset.model';
import { AssetService } from './asset.service';
import { EmployeeService } from './employee.service';
import { InventoryService } from './inventory.service';

export interface SearchIndex {
  assets: Asset[];
  employees: Employee[];
  inventory: InventoryItem[];
}

/** Loads everything the header search needs; a failing endpoint just yields an empty list. */
@Injectable({ providedIn: 'root' })
export class SearchService {
  constructor(
    private assets: AssetService,
    private employees: EmployeeService,
    private inventory: InventoryService
  ) {}

  load(): Observable<SearchIndex> {
    return forkJoin({
      assets: this.assets.getAll().pipe(catchError(() => of([] as Asset[]))),
      employees: this.employees.getAll().pipe(catchError(() => of([] as Employee[]))),
      inventory: this.inventory.getAll().pipe(catchError(() => of([] as InventoryItem[])))
    });
  }
}
