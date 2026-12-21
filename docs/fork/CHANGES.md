# Журнал правок форка

Новые записи добавляются в конец, шаблон в `CLAUDE.md`. Целиком читать только при переносе изменений из основного репозитория.

## 2026-12-22. Нет стрелочки раскрытия у пустых категорий и папок

- **Что:** если внутри пусто, стрелочка не показывается, отступ сохраняется. Раньше она была всегда.
- **Зачем:** стрелочка у пустого элемента обманывает, раскрывать там нечего.
- **Где:**
  - категории слева: `src/Views/Repository.axaml` (`Classes.empty` у `group_expander`), стиль `group_expander.empty` в `src/Resources/Styles.axaml`;
  - ветки и изменения: `src/Views/BranchTree.axaml`, `src/Views/ChangeCollectionView.axaml` (`IsVisible` стрелочки привязан к `Children`);
  - новая вкладка: `src/Views/Welcome.axaml`, свойство `RepositoryNode.HasSubNodes`, его заполняет `Welcome.MakeTreeRows`;
  - окно перемещения: `src/Views/MoveRepositoryNode.axaml`, `src/ViewModels/MoveRepositoryNode.cs`. Там видны только папки, поэтому папка с одними репозиториями считается пустой.
- **При переносе:** новым категориям в боковой панели тоже нужен `Classes.empty`. Локальные ветки проверяются по `LocalBranchTrees`, а не по `LocalBranchesCount`: счётчик не учитывает detached HEAD. Дерево файлов ревизии не менялось намеренно: дети там грузятся при раскрытии, и до него папка выглядит пустой.
